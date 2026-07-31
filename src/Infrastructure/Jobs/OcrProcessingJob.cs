using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;
using Hangfire;

namespace Apex.Infrastructure.Jobs
{
    /// <summary>
    /// Simulated OCR processor: Pending → Processing → Completed/Failed.
    /// Uses ThreadPool when Hangfire storage is unavailable (typical local IIS Express).
    /// </summary>
    public static class OcrProcessingJob
    {
        private static readonly object Sync = new object();
        private static Timer _hostTimer;
        private static int _hostStarted;

        public static string Enqueue(int ocrJobOrDocumentId)
        {
            // Always schedule via ThreadPool — Hangfire has no SQL storage in local IIS Express.
            Schedule(ocrJobOrDocumentId);
            try
            {
                return BackgroundJob.Enqueue(() => Process(ocrJobOrDocumentId));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[OcrProcessingJob] Hangfire enqueue skipped: " + ex.Message);
                return "threadpool:" + ocrJobOrDocumentId;
            }
        }

        public static void EnqueueBatch(IEnumerable<int> ids)
        {
            foreach (var id in ids ?? Enumerable.Empty<int>())
            {
                Enqueue(id);
            }
        }

        public static void EnqueueJob(int ocrJobId)
        {
            Enqueue(ocrJobId);
        }

        /// <summary>
        /// Hangfire / ThreadPool entry point. <paramref name="id"/> may be an OcrJobId or DocumentId.
        /// </summary>
        public static void Process(int id)
        {
            ProcessCore(id, applyDelay: true);
        }

        private static void ProcessCore(int id, bool applyDelay)
        {
            if (!IsSimulatorEnabled())
            {
                return;
            }

            if (applyDelay)
            {
                var delayMs = GetDelayMs();
                if (delayMs > 0)
                {
                    Thread.Sleep(Math.Min(delayMs, 10000));
                }
            }

            using (var conn = OpenConnection())
            {
                conn.Open();
                if (TryProcessJob(conn, id))
                {
                    return;
                }

                ProcessPendingForDocument(conn, id);
            }
        }

        public static int ProcessPendingBatch(int maxJobs = 20)
        {
            if (!IsSimulatorEnabled())
            {
                return 0;
            }

            var processed = 0;
            using (var conn = OpenConnection())
            {
                conn.Open();
                var jobIds = new List<int>();
                using (var cmd = new SqlCommand(@"
SELECT TOP (@max) OcrJobId
FROM dbo.OcrJobs
WHERE StatusCode IN (N'Pending', N'Queued', N'Processing')
ORDER BY CreatedDate ASC;", conn))
                {
                    cmd.Parameters.AddWithValue("@max", Math.Max(1, maxJobs));
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            jobIds.Add(r.GetInt32(0));
                        }
                    }
                }

                foreach (var jobId in jobIds)
                {
                    if (TryProcessJob(conn, jobId))
                    {
                        processed++;
                    }
                }
            }

            return processed;
        }

        public static void StartSimulatorHost()
        {
            if (!IsSimulatorEnabled())
            {
                return;
            }

            if (Interlocked.Exchange(ref _hostStarted, 1) == 1)
            {
                return;
            }

            var intervalMs = GetPollIntervalMs();
            lock (Sync)
            {
                if (_hostTimer != null)
                {
                    return;
                }

                _hostTimer = new Timer(
                    _ =>
                    {
                        try
                        {
                            ProcessPendingBatch(10);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine("[OcrProcessingJob] host tick failed: " + ex.Message);
                        }
                    },
                    null,
                    dueTime: 1500,
                    period: intervalMs);
            }
        }

        private static void Schedule(int id)
        {
            if (!IsSimulatorEnabled())
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    ProcessCore(id, applyDelay: true);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("[OcrProcessingJob] ThreadPool process failed: " + ex.Message);
                }
            });
        }

        private static void ProcessPendingForDocument(SqlConnection conn, int documentId)
        {
            var jobIds = new List<int>();
            using (var cmd = new SqlCommand(@"
SELECT OcrJobId
FROM dbo.OcrJobs
WHERE DocumentId = @docId
  AND StatusCode IN (N'Pending', N'Queued', N'Processing')
ORDER BY CreatedDate ASC;", conn))
            {
                cmd.Parameters.AddWithValue("@docId", documentId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        jobIds.Add(r.GetInt32(0));
                    }
                }
            }

            foreach (var jobId in jobIds)
            {
                TryProcessJob(conn, jobId);
            }
        }

        private static bool TryProcessJob(SqlConnection conn, int ocrJobId)
        {
            int documentId;
            string status;
            string existingText;
            string title;
            string fileName;

            using (var cmd = new SqlCommand(@"
SELECT j.OcrJobId, j.DocumentId, j.StatusCode, ISNULL(j.ExtractedText, N''),
       ISNULL(d.Title, N''), ISNULL(d.FileName, N'')
FROM dbo.OcrJobs j
INNER JOIN dbo.Documents d ON d.DocumentId = j.DocumentId
WHERE j.OcrJobId = @id;", conn))
            {
                cmd.Parameters.AddWithValue("@id", ocrJobId);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read())
                    {
                        return false;
                    }

                    documentId = r.GetInt32(1);
                    status = r.GetString(2);
                    existingText = r.GetString(3);
                    title = r.GetString(4);
                    fileName = r.GetString(5);
                }
            }

            if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "Failed", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            using (var mark = new SqlCommand(@"
UPDATE dbo.OcrJobs
SET StatusCode = N'Processing',
    StartedDate = ISNULL(StartedDate, SYSUTCDATETIME()),
    ErrorMessage = NULL
WHERE OcrJobId = @id
  AND StatusCode IN (N'Pending', N'Queued', N'Processing');", conn))
            {
                mark.Parameters.AddWithValue("@id", ocrJobId);
                mark.ExecuteNonQuery();
            }

            var forceFail = ContainsAny(title + " " + fileName, "fail", "corrupt", "unreadable");
            if (forceFail)
            {
                using (var fail = new SqlCommand(@"
UPDATE dbo.OcrJobs
SET StatusCode = N'Failed',
    CompletedDate = SYSUTCDATETIME(),
    ConfidenceScore = NULL,
    ErrorMessage = N'Simulated OCR failure (filename/title heuristic).',
    ExtractedText = NULL
WHERE OcrJobId = @id;", conn))
                {
                    fail.Parameters.AddWithValue("@id", ocrJobId);
                    fail.ExecuteNonQuery();
                }

                return true;
            }

            var text = string.IsNullOrWhiteSpace(existingText)
                ? BuildSimulatedText(documentId, title, fileName)
                : existingText.Trim();
            var confidence = ComputeConfidence(fileName, title);

            using (var done = new SqlCommand(@"
UPDATE dbo.OcrJobs
SET StatusCode = N'Completed',
    CompletedDate = SYSUTCDATETIME(),
    ExtractedText = @text,
    ConfidenceScore = @conf,
    ErrorMessage = NULL
WHERE OcrJobId = @id;", conn))
            {
                done.Parameters.AddWithValue("@id", ocrJobId);
                done.Parameters.AddWithValue("@text", text);
                done.Parameters.AddWithValue("@conf", confidence);
                done.ExecuteNonQuery();
            }

            UpsertOcrMetadata(conn, documentId, text, confidence);
            return true;
        }

        private static void UpsertOcrMetadata(SqlConnection conn, int documentId, string text, decimal confidence)
        {
            var shortText = text.Length > 4000 ? text.Substring(0, 4000) : text;
            using (var del = new SqlCommand(@"
DELETE FROM dbo.DocumentMetadata
WHERE DocumentId = @id AND MetadataKey IN (N'ocrText', N'ocrConfidence', N'ocrSimulator');", conn))
            {
                del.Parameters.AddWithValue("@id", documentId);
                del.ExecuteNonQuery();
            }

            InsertMeta(conn, documentId, "ocrText", shortText);
            InsertMeta(conn, documentId, "ocrConfidence", confidence.ToString("0.00", CultureInfo.InvariantCulture));
            InsertMeta(conn, documentId, "ocrSimulator", "true");
        }

        private static void InsertMeta(SqlConnection conn, int documentId, string key, string value)
        {
            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.DocumentMetadata (DocumentId, MetadataKey, MetadataValue, CreatedDate)
VALUES (@id, @key, @val, SYSUTCDATETIME());", conn))
            {
                cmd.Parameters.AddWithValue("@id", documentId);
                cmd.Parameters.AddWithValue("@key", key);
                cmd.Parameters.AddWithValue("@val", value ?? "");
                cmd.ExecuteNonQuery();
            }
        }

        private static string BuildSimulatedText(int documentId, string title, string fileName)
        {
            var ext = System.IO.Path.GetExtension(fileName ?? "").Trim('.').ToUpperInvariant();
            if (string.IsNullOrEmpty(ext))
            {
                ext = "UNK";
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "[ACIP OCR Simulator]\nDocumentId: {0}\nTitle: {1}\nFile: {2}\nDetected type: {3}\nExtracted at: {4:o}\n\nSample clauses:\n- Named insured and policy period acknowledged.\n- Coverage summary lines detected from {3} layout heuristics.\n- No external OCR vendor was called.",
                documentId,
                string.IsNullOrWhiteSpace(title) ? "(untitled)" : title.Trim(),
                string.IsNullOrWhiteSpace(fileName) ? "(none)" : fileName.Trim(),
                ext,
                DateTime.UtcNow);
        }

        private static decimal ComputeConfidence(string fileName, string title)
        {
            var ext = System.IO.Path.GetExtension(fileName ?? "").ToLowerInvariant();
            decimal score = 78.0m;
            if (ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".tif" || ext == ".tiff")
            {
                score = 91.5m;
            }
            else if (ext == ".txt" || ext == ".csv")
            {
                score = 96.0m;
            }
            else if (ext == ".doc" || ext == ".docx")
            {
                score = 85.0m;
            }

            if (ContainsAny(title + " " + fileName, "scan", "fax", "copy"))
            {
                score -= 8.0m;
            }

            if (score < 55.0m) score = 55.0m;
            if (score > 99.5m) score = 99.5m;
            return Math.Round(score, 2);
        }

        private static bool ContainsAny(string haystack, params string[] needles)
        {
            if (string.IsNullOrEmpty(haystack) || needles == null)
            {
                return false;
            }

            foreach (var n in needles)
            {
                if (!string.IsNullOrEmpty(n)
                    && haystack.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSimulatorEnabled()
        {
            var raw = ConfigurationManager.AppSettings["Apex.Ocr.SimulatorEnabled"];
            if (string.IsNullOrWhiteSpace(raw))
            {
                return true;
            }

            return !string.Equals(raw.Trim(), "false", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(raw.Trim(), "0", StringComparison.OrdinalIgnoreCase);
        }

        private static int GetDelayMs()
        {
            int delay;
            if (int.TryParse(ConfigurationManager.AppSettings["Apex.Ocr.SimulatorDelayMs"], out delay)
                && delay >= 0)
            {
                return delay;
            }

            return 1500;
        }

        private static int GetPollIntervalMs()
        {
            int interval;
            if (int.TryParse(ConfigurationManager.AppSettings["Apex.Ocr.SimulatorPollMs"], out interval)
                && interval >= 1000)
            {
                return interval;
            }

            return 3000;
        }

        private static SqlConnection OpenConnection()
        {
            var cs = ConfigurationManager.ConnectionStrings["ApexDb"];
            var connectionString = cs != null && !string.IsNullOrWhiteSpace(cs.ConnectionString)
                ? cs.ConnectionString
                : @"Server=(localdb)\MSSQLLocalDB;Database=ApexInsurance;Integrated Security=true;MultipleActiveResultSets=true;";
            return new SqlConnection(connectionString);
        }
    }
}
