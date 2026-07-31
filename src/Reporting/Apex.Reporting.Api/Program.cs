using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using Apex.Reporting.Core;
using Newtonsoft.Json;
using RabbitMQ.Client;

namespace Apex.Reporting.Api
{
    /// <summary>
    /// Lightweight Reporting Platform host (HttpListener).
    /// Generate → RabbitMQ; Worker posts results back to /api/internal/ingest.
    /// </summary>
    internal static class Program
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented
        };

        private static void Main(string[] args)
        {
            var listen = ReportingSettings.PortalListenUrl;
            if (!listen.EndsWith("/")) listen += "/";

            var www = FindWwwRoot();
            Console.WriteLine("ACIP Reporting Platform");
            Console.WriteLine("  Listen:  " + listen);
            Console.WriteLine("  WWW:     " + www);
            Console.WriteLine("  Rabbit:  " + ReportingSettings.RabbitHost + ":" + ReportingSettings.RabbitPort);
            Console.WriteLine("  DB:      " + Mask(ReportingSettings.ApexConnectionString));
            Console.WriteLine();

            EnsureRabbitTopology();

            var listener = new HttpListener();
            listener.Prefixes.Add(listen);
            listener.Start();
            Console.WriteLine("Ready. Open " + listen.TrimEnd('/') + " in a browser.");
            Console.WriteLine("Press Ctrl+C to stop.");

            while (true)
            {
                var ctx = listener.GetContext();
                ThreadPool.QueueUserWorkItem(_ => Handle(ctx, www));
            }
        }

        private static void Handle(HttpListenerContext ctx, string www)
        {
            try
            {
                var req = ctx.Request;
                var path = (req.Url.AbsolutePath ?? "/").TrimEnd('/');
                if (string.IsNullOrEmpty(path)) path = "/";

                if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                {
                    HandleApi(ctx, path);
                    return;
                }

                ServeStatic(ctx, www, path == "/" ? "/index.html" : path);
            }
            catch (Exception ex)
            {
                try { WriteJson(ctx, 500, new { error = ex.Message }); }
                catch { /* ignore */ }
            }
        }

        private static void HandleApi(HttpListenerContext ctx, string path)
        {
            var method = ctx.Request.HttpMethod.ToUpperInvariant();

            if (method == "OPTIONS")
            {
                AddCors(ctx.Response);
                ctx.Response.StatusCode = 204;
                ctx.Response.Close();
                return;
            }

            if (method == "GET" && path.Equals("/api/health", StringComparison.OrdinalIgnoreCase))
            {
                WriteJson(ctx, 200, ReportStore.Health());
                return;
            }

            if (method == "GET" && path.Equals("/api/catalog", StringComparison.OrdinalIgnoreCase))
            {
                WriteJson(ctx, 200, new { items = ReportStore.ListCatalog() });
                return;
            }

            if (method == "GET" && path.Equals("/api/jobs", StringComparison.OrdinalIgnoreCase))
            {
                WriteJson(ctx, 200, new { items = ReportStore.ListJobs(75) });
                return;
            }

            if (method == "GET" && path.StartsWith("/api/jobs/", StringComparison.OrdinalIgnoreCase))
            {
                var key = path.Substring("/api/jobs/".Length);
                var job = ReportStore.GetJob(key);
                if (job == null)
                {
                    WriteJson(ctx, 404, new { error = "Job not found" });
                    return;
                }
                WriteJson(ctx, 200, job);
                return;
            }

            if (method == "POST" && path.Equals("/api/jobs", StringComparison.OrdinalIgnoreCase))
            {
                var body = ReadBody(ctx.Request);
                var req = JsonConvert.DeserializeObject<Dictionary<string, string>>(body) ?? new Dictionary<string, string>();
                string reportCode;
                req.TryGetValue("reportCode", out reportCode);
                string requestedBy;
                req.TryGetValue("requestedBy", out requestedBy);
                string correlationId;
                req.TryGetValue("correlationId", out correlationId);

                if (string.IsNullOrWhiteSpace(reportCode))
                {
                    WriteJson(ctx, 400, new { error = "reportCode is required" });
                    return;
                }

                long jobId;
                var jobKey = ReportStore.CreateJob(reportCode, requestedBy ?? "reporting-portal", correlationId, out jobId);
                var messageId = Guid.NewGuid().ToString("N");
                var message = new ReportGenerateMessage
                {
                    MessageId = messageId,
                    MessageType = "commands.reports.generate",
                    JobKey = jobKey,
                    ReportCode = reportCode.Trim().ToUpperInvariant(),
                    CorrelationId = correlationId ?? ("corr-" + jobKey.ToLowerInvariant()),
                    RequestedBy = requestedBy ?? "reporting-portal",
                    OccurredAtUtc = DateTime.UtcNow
                };

                try
                {
                    using (var conn = RabbitTopology.CreateConnection())
                    using (var ch = conn.CreateModel())
                    {
                        RabbitTopology.PublishGenerate(ch, message);
                    }
                    ReportStore.MarkPublished(jobId, messageId);
                }
                catch (Exception ex)
                {
                    ReportStore.MarkFailed(jobKey, "RabbitMQ publish failed: " + ex.Message);
                    WriteJson(ctx, 502, new
                    {
                        error = "Failed to publish to RabbitMQ. Is the Windows RabbitMQ service running?",
                        detail = ex.Message,
                        jobKey
                    });
                    return;
                }

                WriteJson(ctx, 202, new
                {
                    accepted = true,
                    status = "Queued",
                    jobKey,
                    reportJobId = jobId,
                    rabbitMessageId = messageId,
                    message = "Published to RabbitMQ. Start Apex.Reporting.Worker to process."
                });
                return;
            }

            if (method == "POST" && path.Equals("/api/internal/ingest", StringComparison.OrdinalIgnoreCase))
            {
                var body = ReadBody(ctx.Request);
                var ingest = JsonConvert.DeserializeObject<IngestRequest>(body);
                if (ingest == null || string.IsNullOrWhiteSpace(ingest.JobKey))
                {
                    WriteJson(ctx, 400, new { error = "jobKey required" });
                    return;
                }

                if (string.Equals(ingest.Status, "Failed", StringComparison.OrdinalIgnoreCase))
                {
                    ReportStore.MarkFailed(ingest.JobKey, ingest.ErrorMessage ?? "Worker failed");
                    WriteJson(ctx, 200, new { ok = true, status = "Failed" });
                    return;
                }

                ReportStore.IngestResult(ingest.JobKey, ingest.ReportCode, ingest.Result, ingest.SummaryText);
                WriteJson(ctx, 200, new { ok = true, status = "Completed" });
                return;
            }

            WriteJson(ctx, 404, new { error = "Not found", path });
        }

        private sealed class IngestRequest
        {
            [JsonProperty("jobKey")]
            public string JobKey { get; set; }

            [JsonProperty("reportCode")]
            public string ReportCode { get; set; }

            [JsonProperty("status")]
            public string Status { get; set; }

            [JsonProperty("summaryText")]
            public string SummaryText { get; set; }

            [JsonProperty("errorMessage")]
            public string ErrorMessage { get; set; }

            [JsonProperty("result")]
            public object Result { get; set; }
        }

        private static void ServeStatic(HttpListenerContext ctx, string www, string path)
        {
            var relative = path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            if (relative.Contains(".."))
            {
                ctx.Response.StatusCode = 400;
                ctx.Response.Close();
                return;
            }

            var full = Path.Combine(www, relative);
            if (!File.Exists(full))
            {
                WriteJson(ctx, 404, new { error = "File not found" });
                return;
            }

            var bytes = File.ReadAllBytes(full);
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = GuessContentType(full);
            ctx.Response.ContentLength64 = bytes.Length;
            AddCors(ctx.Response);
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.Close();
        }

        private static string GuessContentType(string path)
        {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".html") return "text/html; charset=utf-8";
            if (ext == ".css") return "text/css; charset=utf-8";
            if (ext == ".js") return "application/javascript; charset=utf-8";
            if (ext == ".json") return "application/json";
            if (ext == ".svg") return "image/svg+xml";
            return "application/octet-stream";
        }

        private static void WriteJson(HttpListenerContext ctx, int status, object payload)
        {
            var json = JsonConvert.SerializeObject(payload, JsonSettings);
            var bytes = Encoding.UTF8.GetBytes(json);
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.ContentLength64 = bytes.Length;
            AddCors(ctx.Response);
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.Close();
        }

        private static void AddCors(HttpListenerResponse res)
        {
            res.Headers["Access-Control-Allow-Origin"] = "*";
            res.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
            res.Headers["Access-Control-Allow-Headers"] = "Content-Type";
        }

        private static string ReadBody(HttpListenerRequest req)
        {
            using (var reader = new StreamReader(req.InputStream, req.ContentEncoding ?? Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static void EnsureRabbitTopology()
        {
            try
            {
                using (var conn = RabbitTopology.CreateConnection())
                using (var ch = conn.CreateModel())
                {
                    RabbitTopology.Declare(ch);
                }
                Console.WriteLine("RabbitMQ topology OK (" + ReportingSettings.QueueName + ").");
            }
            catch (Exception ex)
            {
                Console.WriteLine("WARNING: Could not reach RabbitMQ: " + ex.Message);
                Console.WriteLine("Start the Windows RabbitMQ service, then retry Generate.");
            }
        }

        private static string FindWwwRoot()
        {
            var candidates = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "www"),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "www")),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "www"))
            };
            foreach (var c in candidates)
            {
                if (Directory.Exists(c)) return c;
            }
            var fallback = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "www");
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        private static string Mask(string cs)
        {
            if (string.IsNullOrEmpty(cs)) return cs;
            return cs.Length > 80 ? cs.Substring(0, 80) + "..." : cs;
        }
    }
}
