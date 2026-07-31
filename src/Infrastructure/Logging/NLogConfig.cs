using System;
using System.IO;
using NLog;
using NLog.Config;
using NLog.Targets;

namespace Apex.Infrastructure.Logging
{
    /// <summary>
    /// NLog configuration - kept alongside Serilog because Claims team still reads NLog files.
    /// </summary>
    public static class NLogConfig
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public static void Initialize(string logDirectory = null)
        {
            var config = new LoggingConfiguration();
            var logPath = logDirectory ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "apex-nlog-${shortdate}.log");

            var fileTarget = new FileTarget("file")
            {
                FileName = logPath,
                Layout = "${longdate}|${level:uppercase=true}|${logger}|${message} ${exception:format=tostring}"
            };

            config.AddRule(LogLevel.Debug, LogLevel.Fatal, fileTarget);
            LogManager.Configuration = config;

            Logger.Info("NLog initialized - dual logging with Serilog is technical debt (APEX-882)");
        }
    }
}
