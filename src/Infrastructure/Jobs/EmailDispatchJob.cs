using System;
using System.Collections.Generic;
using Hangfire;
using Newtonsoft.Json;

namespace Apex.Infrastructure.Jobs
{
    public static class EmailDispatchJob
    {
        public static string Enqueue(Dictionary<string, object> request)
        {
            var serialized = request != null ? JsonConvert.SerializeObject(request) : "{}";
            return BackgroundJob.Enqueue(() => Dispatch(serialized));
        }

        public static void Dispatch(string requestJson)
        {
            Console.WriteLine("[EmailDispatchJob] Dispatching email at {0:o}", DateTime.UtcNow);
            Console.WriteLine("[EmailDispatchJob] Payload: {0}", requestJson);

            // NOTE(2019): SMTP relay configured in Web.config - do not hardcode credentials
            System.Threading.Thread.Sleep(100);
            Console.WriteLine("[EmailDispatchJob] Email queued for delivery.");
        }
    }
}
