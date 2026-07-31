using System;
using System.Configuration;

namespace Apex.Reporting.Core
{
    public static class ReportingSettings
    {
        public static string ApexConnectionString
        {
            get
            {
                var cs = ConfigurationManager.ConnectionStrings["ApexDb"];
                if (cs != null && !string.IsNullOrWhiteSpace(cs.ConnectionString))
                {
                    return cs.ConnectionString;
                }

                return @"Server=(localdb)\MSSQLLocalDB;Database=ApexInsurance;Integrated Security=true;MultipleActiveResultSets=true;";
            }
        }

        public static string RabbitHost
        {
            get { return GetApp("Apex.Reporting.RabbitMq.Host", "localhost"); }
        }

        public static int RabbitPort
        {
            get
            {
                int port;
                return int.TryParse(GetApp("Apex.Reporting.RabbitMq.Port", "5672"), out port) ? port : 5672;
            }
        }

        public static string RabbitUser
        {
            get { return GetApp("Apex.Reporting.RabbitMq.User", "guest"); }
        }

        public static string RabbitPassword
        {
            get { return GetApp("Apex.Reporting.RabbitMq.Password", "guest"); }
        }

        public static string RabbitVHost
        {
            get { return GetApp("Apex.Reporting.RabbitMq.VHost", "/"); }
        }

        public static string ExchangeName
        {
            get { return GetApp("Apex.Reporting.RabbitMq.Exchange", "acip.reports"); }
        }

        public static string QueueName
        {
            get { return GetApp("Apex.Reporting.RabbitMq.Queue", "q.reports.generate"); }
        }

        public static string RoutingKey
        {
            get { return GetApp("Apex.Reporting.RabbitMq.RoutingKey", "reports.generate"); }
        }

        public static string ReportingApiBaseUrl
        {
            get { return GetApp("Apex.Reporting.ApiBaseUrl", "http://localhost:56124").TrimEnd('/'); }
        }

        public static string PortalListenUrl
        {
            get { return GetApp("Apex.Reporting.ListenUrl", "http://localhost:56124/"); }
        }

        private static string GetApp(string key, string fallback)
        {
            var raw = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(raw) ? fallback : raw.Trim();
        }
    }
}
