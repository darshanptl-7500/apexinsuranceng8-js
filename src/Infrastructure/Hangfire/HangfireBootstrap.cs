using System;
using Hangfire;

namespace Apex.Infrastructure.Hangfire
{
    public static class HangfireBootstrap
    {
        private static bool _configured;

        public static void Configure()
        {
            if (_configured)
            {
                return;
            }

            // TODO(2019): add Hangfire.SqlServer storage - currently configured in Api Startup
            GlobalConfiguration.Configuration
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings();

            _configured = true;
        }

        public static void EnqueueSampleJob()
        {
            // FIXME: remove after background job framework validation
            BackgroundJob.Enqueue(() => SampleHeartbeat());
        }

        public static void SampleHeartbeat()
        {
            Console.WriteLine("Hangfire heartbeat at " + DateTime.UtcNow.ToString("o"));
        }
    }
}
