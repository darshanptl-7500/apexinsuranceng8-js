using System;
using System.IO;
using Serilog;
using Serilog.Events;

namespace Apex.Infrastructure.Logging
{
    public static class SerilogConfig
    {
        private static bool _initialized;

        public static void Initialize(string logDirectory = null)
        {
            if (_initialized)
            {
                return;
            }

            var path = logDirectory ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "apex-serilog-.log");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "Apex.Api")
                .WriteTo.File(path, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30)
                .CreateLogger();

            _initialized = true;
            Log.Information("Serilog initialized at {UtcNow}", DateTime.UtcNow);
        }

        public static void Shutdown()
        {
            Log.CloseAndFlush();
            _initialized = false;
        }
    }
}
