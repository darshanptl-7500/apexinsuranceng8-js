using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Apex.Reporting.Core
{
    public sealed class ReportCatalogItem
    {
        public string ReportCode { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string FormatHint { get; set; }
    }

    public class ReportJobSummary
    {
        public long ReportJobId { get; set; }
        public string JobKey { get; set; }
        public string ReportCode { get; set; }
        public string ReportName { get; set; }
        public string Category { get; set; }
        public string StatusCode { get; set; }
        public string RequestedBy { get; set; }
        public string CorrelationId { get; set; }
        public string SummaryText { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime QueuedAtUtc { get; set; }
        public DateTime? StartedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public int AttemptCount { get; set; }
    }

    public class ReportJobDetail : ReportJobSummary
    {
        public JToken Result { get; set; }
        public List<object> DeliveryLog { get; set; }
    }

    public static class ReportStore
    {
        public static List<ReportCatalogItem> ListCatalog()
        {
            var items = new List<ReportCatalogItem>();
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
SELECT ReportCode, Name, Category, Description, FormatHint
FROM dbo.ReportingCatalog
WHERE IsActive = 1
ORDER BY SortOrder, Name;", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    items.Add(new ReportCatalogItem
                    {
                        ReportCode = r.GetString(0),
                        Name = r.GetString(1),
                        Category = r.GetString(2),
                        Description = r.GetString(3),
                        FormatHint = r.GetString(4)
                    });
                }
            }
            return items;
        }

        public static string CreateJob(string reportCode, string requestedBy, string correlationId, out long reportJobId)
        {
            if (string.IsNullOrWhiteSpace(reportCode))
            {
                throw new ArgumentException("reportCode is required.");
            }

            var jobKey = "RJ-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            var corr = string.IsNullOrWhiteSpace(correlationId)
                ? "corr-" + jobKey.ToLowerInvariant()
                : correlationId.Trim();

            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ReportingJobs
    (JobKey, ReportCode, StatusCode, RequestedBy, CorrelationId, QueuedAtUtc, AttemptCount)
OUTPUT INSERTED.ReportJobId
VALUES
    (@key, @code, N'Queued', @by, @corr, SYSUTCDATETIME(), 0);", conn))
            {
                cmd.Parameters.AddWithValue("@key", jobKey);
                cmd.Parameters.AddWithValue("@code", reportCode.Trim());
                cmd.Parameters.AddWithValue("@by", (object)requestedBy ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@corr", corr);
                reportJobId = Convert.ToInt64(cmd.ExecuteScalar());
            }

            AddDelivery(reportJobId, "Queued", "Job created in Reporting Platform.");
            return jobKey;
        }

        public static void MarkPublished(long reportJobId, string rabbitMessageId)
        {
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
UPDATE dbo.ReportingJobs
SET RabbitMessageId = @mid, StatusCode = N'Queued'
WHERE ReportJobId = @id;", conn))
            {
                cmd.Parameters.AddWithValue("@mid", (object)rabbitMessageId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@id", reportJobId);
                cmd.ExecuteNonQuery();
            }
            AddDelivery(reportJobId, "Published", "Published to RabbitMQ queue q.reports.generate.");
        }

        public static void MarkProcessing(string jobKey)
        {
            long id;
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
UPDATE dbo.ReportingJobs
SET StatusCode = N'Processing',
    StartedAtUtc = ISNULL(StartedAtUtc, SYSUTCDATETIME()),
    AttemptCount = AttemptCount + 1
WHERE JobKey = @key;
SELECT ReportJobId FROM dbo.ReportingJobs WHERE JobKey = @key;", conn))
            {
                cmd.Parameters.AddWithValue("@key", jobKey);
                id = Convert.ToInt64(cmd.ExecuteScalar());
            }
            AddDelivery(id, "Processing", "Worker started generating report from ACIP LocalDB.");
        }

        public static void IngestResult(string jobKey, string reportCode, object result, string summaryText)
        {
            var json = JsonConvert.SerializeObject(result);
            long id;
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
UPDATE dbo.ReportingJobs
SET StatusCode = N'Completed',
    ResultJson = @json,
    SummaryText = @summary,
    CompletedAtUtc = SYSUTCDATETIME(),
    ErrorMessage = NULL
WHERE JobKey = @key;
SELECT ReportJobId FROM dbo.ReportingJobs WHERE JobKey = @key;", conn))
            {
                cmd.Parameters.AddWithValue("@json", json);
                cmd.Parameters.AddWithValue("@summary", (object)summaryText ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@key", jobKey);
                id = Convert.ToInt64(cmd.ExecuteScalar());
            }
            AddDelivery(id, "Completed", "Ingest API stored ACIP-backed report payload (" + reportCode + ").");
        }

        public static void MarkFailed(string jobKey, string error)
        {
            long id;
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
UPDATE dbo.ReportingJobs
SET StatusCode = N'Failed',
    ErrorMessage = @err,
    CompletedAtUtc = SYSUTCDATETIME()
WHERE JobKey = @key;
SELECT ReportJobId FROM dbo.ReportingJobs WHERE JobKey = @key;", conn))
            {
                cmd.Parameters.AddWithValue("@err", error ?? "Unknown error");
                cmd.Parameters.AddWithValue("@key", jobKey);
                var scalar = cmd.ExecuteScalar();
                if (scalar == null || scalar == DBNull.Value) return;
                id = Convert.ToInt64(scalar);
            }
            AddDelivery(id, "Failed", error);
        }

        public static List<ReportJobSummary> ListJobs(int take = 50)
        {
            var items = new List<ReportJobSummary>();
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
SELECT TOP (@take)
    j.ReportJobId, j.JobKey, j.ReportCode, c.Name, c.Category, j.StatusCode,
    j.RequestedBy, j.CorrelationId, j.SummaryText, j.ErrorMessage,
    j.QueuedAtUtc, j.StartedAtUtc, j.CompletedAtUtc, j.AttemptCount
FROM dbo.ReportingJobs j
INNER JOIN dbo.ReportingCatalog c ON c.ReportCode = j.ReportCode
ORDER BY j.ReportJobId DESC;", conn))
            {
                cmd.Parameters.AddWithValue("@take", Math.Max(1, Math.Min(take, 200)));
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        items.Add(ReadSummary(r));
                    }
                }
            }
            return items;
        }

        public static ReportJobDetail GetJob(string jobKey)
        {
            ReportJobDetail detail = null;
            using (var conn = Open())
            {
                using (var cmd = new SqlCommand(@"
SELECT
    j.ReportJobId, j.JobKey, j.ReportCode, c.Name, c.Category, j.StatusCode,
    j.RequestedBy, j.CorrelationId, j.SummaryText, j.ErrorMessage,
    j.QueuedAtUtc, j.StartedAtUtc, j.CompletedAtUtc, j.AttemptCount, j.ResultJson
FROM dbo.ReportingJobs j
INNER JOIN dbo.ReportingCatalog c ON c.ReportCode = j.ReportCode
WHERE j.JobKey = @key;", conn))
                {
                    cmd.Parameters.AddWithValue("@key", jobKey);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return null;
                        detail = new ReportJobDetail
                        {
                            ReportJobId = r.GetInt64(0),
                            JobKey = r.GetString(1),
                            ReportCode = r.GetString(2),
                            ReportName = r.GetString(3),
                            Category = r.GetString(4),
                            StatusCode = r.GetString(5),
                            RequestedBy = r.IsDBNull(6) ? null : r.GetString(6),
                            CorrelationId = r.IsDBNull(7) ? null : r.GetString(7),
                            SummaryText = r.IsDBNull(8) ? null : r.GetString(8),
                            ErrorMessage = r.IsDBNull(9) ? null : r.GetString(9),
                            QueuedAtUtc = r.GetDateTime(10),
                            StartedAtUtc = r.IsDBNull(11) ? (DateTime?)null : r.GetDateTime(11),
                            CompletedAtUtc = r.IsDBNull(12) ? (DateTime?)null : r.GetDateTime(12),
                            AttemptCount = r.GetInt32(13),
                            Result = r.IsDBNull(14) ? null : JToken.Parse(r.GetString(14)),
                            DeliveryLog = new List<object>()
                        };
                    }
                }

                using (var log = new SqlCommand(@"
SELECT EventCode, Detail, CreatedAtUtc
FROM dbo.ReportingDeliveryLog
WHERE ReportJobId = @id
ORDER BY DeliveryId;", conn))
                {
                    log.Parameters.AddWithValue("@id", detail.ReportJobId);
                    using (var r = log.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            detail.DeliveryLog.Add(new
                            {
                                eventCode = r.GetString(0),
                                detail = r.IsDBNull(1) ? null : r.GetString(1),
                                atUtc = r.GetDateTime(2)
                            });
                        }
                    }
                }
            }
            return detail;
        }

        public static object Health()
        {
            int queued = 0, processing = 0, completed = 0, failed = 0, catalog = 0;
            using (var conn = Open())
            {
                using (var cmd = new SqlCommand(@"
SELECT
    SUM(CASE WHEN StatusCode = N'Queued' THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode = N'Processing' THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode = N'Completed' THEN 1 ELSE 0 END),
    SUM(CASE WHEN StatusCode = N'Failed' THEN 1 ELSE 0 END)
FROM dbo.ReportingJobs;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        queued = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                        processing = r.IsDBNull(1) ? 0 : r.GetInt32(1);
                        completed = r.IsDBNull(2) ? 0 : r.GetInt32(2);
                        failed = r.IsDBNull(3) ? 0 : r.GetInt32(3);
                    }
                }
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.ReportingCatalog WHERE IsActive = 1;", conn))
                {
                    catalog = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }

            var rabbitOk = false;
            string rabbitError = null;
            try
            {
                using (var conn = RabbitTopology.CreateConnection())
                using (var ch = conn.CreateModel())
                {
                    RabbitTopology.Declare(ch);
                    rabbitOk = true;
                }
            }
            catch (Exception ex)
            {
                rabbitError = ex.Message;
            }

            return new
            {
                platform = "ACIP Reporting Platform",
                transport = "RabbitMQ",
                rabbit = new
                {
                    host = ReportingSettings.RabbitHost,
                    port = ReportingSettings.RabbitPort,
                    exchange = ReportingSettings.ExchangeName,
                    queue = ReportingSettings.QueueName,
                    connected = rabbitOk,
                    error = rabbitError
                },
                jobs = new { queued, processing, completed, failed },
                catalogCount = catalog,
                checkedAtUtc = DateTime.UtcNow
            };
        }

        private static ReportJobSummary ReadSummary(IDataRecord r)
        {
            return new ReportJobSummary
            {
                ReportJobId = r.GetInt64(0),
                JobKey = r.GetString(1),
                ReportCode = r.GetString(2),
                ReportName = r.GetString(3),
                Category = r.GetString(4),
                StatusCode = r.GetString(5),
                RequestedBy = r.IsDBNull(6) ? null : r.GetString(6),
                CorrelationId = r.IsDBNull(7) ? null : r.GetString(7),
                SummaryText = r.IsDBNull(8) ? null : r.GetString(8),
                ErrorMessage = r.IsDBNull(9) ? null : r.GetString(9),
                QueuedAtUtc = r.GetDateTime(10),
                StartedAtUtc = r.IsDBNull(11) ? (DateTime?)null : r.GetDateTime(11),
                CompletedAtUtc = r.IsDBNull(12) ? (DateTime?)null : r.GetDateTime(12),
                AttemptCount = r.GetInt32(13)
            };
        }

        private static void AddDelivery(long reportJobId, string eventCode, string detail)
        {
            using (var conn = Open())
            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.ReportingDeliveryLog (ReportJobId, EventCode, Detail)
VALUES (@id, @ev, @detail);", conn))
            {
                cmd.Parameters.AddWithValue("@id", reportJobId);
                cmd.Parameters.AddWithValue("@ev", eventCode);
                cmd.Parameters.AddWithValue("@detail", (object)detail ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private static SqlConnection Open()
        {
            var conn = new SqlConnection(ReportingSettings.ApexConnectionString);
            conn.Open();
            return conn;
        }
    }
}
