using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using Apex.Reporting.Core;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Apex.Reporting.Worker
{
    /// <summary>
    /// Consumes q.reports.generate from native RabbitMQ, builds ACIP report, POSTs to Reporting Integration API.
    /// </summary>
    internal static class Program
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };

        private static void Main(string[] args)
        {
            Console.WriteLine("ACIP Reporting Worker");
            Console.WriteLine("  Rabbit: " + ReportingSettings.RabbitHost + ":" + ReportingSettings.RabbitPort);
            Console.WriteLine("  Queue:  " + ReportingSettings.QueueName);
            Console.WriteLine("  API:    " + ReportingSettings.ReportingApiBaseUrl + "/api/internal/ingest");
            Console.WriteLine();

            IConnection connection = null;
            IModel channel = null;
            try
            {
                connection = RabbitTopology.CreateConnection();
                channel = connection.CreateModel();
                RabbitTopology.Declare(channel);
                channel.BasicQos(0, 1, false);

                var consumer = new EventingBasicConsumer(channel);
                consumer.Received += (sender, ea) =>
                {
                    var json = Encoding.UTF8.GetString(ea.Body);
                    ReportGenerateMessage msg = null;
                    try
                    {
                        msg = JsonConvert.DeserializeObject<ReportGenerateMessage>(json);
                        Console.WriteLine("[{0:HH:mm:ss}] Received {1} ({2})", DateTime.Now, msg.JobKey, msg.ReportCode);
                        Process(msg);
                        channel.BasicAck(ea.DeliveryTag, false);
                        Console.WriteLine("[{0:HH:mm:ss}] Ack {1}", DateTime.Now, msg.JobKey);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("ERROR: " + ex.Message);
                        try
                        {
                            if (msg != null)
                            {
                                PostIngest(new
                                {
                                    jobKey = msg.JobKey,
                                    reportCode = msg.ReportCode,
                                    status = "Failed",
                                    errorMessage = ex.Message
                                });
                            }
                        }
                        catch { /* ignore */ }
                        channel.BasicNack(ea.DeliveryTag, false, false);
                    }
                };

                channel.BasicConsume(ReportingSettings.QueueName, autoAck: false, consumer: consumer);
                Console.WriteLine("Listening… Ctrl+C to stop.");
                Thread.Sleep(Timeout.Infinite);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Failed to connect to RabbitMQ: " + ex.Message);
                Console.WriteLine("Ensure Windows service 'RabbitMQ' is Running (localhost:5672).");
                Environment.ExitCode = 1;
            }
            finally
            {
                if (channel != null) channel.Dispose();
                if (connection != null) connection.Dispose();
            }
        }

        private static void Process(ReportGenerateMessage msg)
        {
            if (msg == null || string.IsNullOrWhiteSpace(msg.JobKey))
            {
                throw new InvalidOperationException("Invalid message (missing jobKey).");
            }

            // Small delay so portal can show Queued → Processing
            Thread.Sleep(1200);

            ReportStore.MarkProcessing(msg.JobKey);

            string summary;
            var result = AcipReportBuilder.Build(msg.ReportCode, out summary);

            Thread.Sleep(800);

            PostIngest(new
            {
                jobKey = msg.JobKey,
                reportCode = msg.ReportCode,
                status = "Completed",
                summaryText = summary,
                result
            });
        }

        private static void PostIngest(object payload)
        {
            var url = ReportingSettings.ReportingApiBaseUrl + "/api/internal/ingest";
            var json = JsonConvert.SerializeObject(payload);
            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
            {
                var resp = Http.PostAsync(url, content).GetAwaiter().GetResult();
                var body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException("Ingest API failed: " + (int)resp.StatusCode + " " + body);
                }
            }
        }
    }
}
