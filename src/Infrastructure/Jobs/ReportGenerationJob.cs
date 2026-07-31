using System;
using System.Collections.Generic;
using Hangfire;
using Newtonsoft.Json;

namespace Apex.Infrastructure.Jobs
{
    public static class ReportGenerationJob
    {
        public static string Enqueue(string reportId, Dictionary<string, object> parameters)
        {
            var serialized = parameters != null ? JsonConvert.SerializeObject(parameters) : "{}";
            return BackgroundJob.Enqueue(() => Generate(reportId, serialized));
        }

        public static void Generate(string reportId, string parametersJson)
        {
            Console.WriteLine(
                "[ReportGenerationJob] Generating report '{0}' with params {1} at {2:o}",
                reportId, parametersJson, DateTime.UtcNow);

            // HACK(2017): report output written to file share - path from appSettings
            var outputPath = @"\\fileserver\reports\" + reportId + "_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".pdf";
            Console.WriteLine("[ReportGenerationJob] Output: {0}", outputPath);
        }
    }
}
