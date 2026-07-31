using System;
using System.Text;
using Newtonsoft.Json;
using RabbitMQ.Client;

namespace Apex.Reporting.Core
{
    public sealed class ReportGenerateMessage
    {
        [JsonProperty("messageId")]
        public string MessageId { get; set; }

        [JsonProperty("messageType")]
        public string MessageType { get; set; }

        [JsonProperty("jobKey")]
        public string JobKey { get; set; }

        [JsonProperty("reportCode")]
        public string ReportCode { get; set; }

        [JsonProperty("correlationId")]
        public string CorrelationId { get; set; }

        [JsonProperty("requestedBy")]
        public string RequestedBy { get; set; }

        [JsonProperty("occurredAtUtc")]
        public DateTime OccurredAtUtc { get; set; }
    }

    public static class RabbitTopology
    {
        public static IConnection CreateConnection()
        {
            var factory = new ConnectionFactory
            {
                HostName = ReportingSettings.RabbitHost,
                Port = ReportingSettings.RabbitPort,
                UserName = ReportingSettings.RabbitUser,
                Password = ReportingSettings.RabbitPassword,
                VirtualHost = ReportingSettings.RabbitVHost,
                AutomaticRecoveryEnabled = true,
                RequestedHeartbeat = 30
            };
            return factory.CreateConnection("acip-reporting");
        }

        public static void Declare(IModel channel)
        {
            channel.ExchangeDeclare(ReportingSettings.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
            channel.QueueDeclare(ReportingSettings.QueueName, durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind(ReportingSettings.QueueName, ReportingSettings.ExchangeName, ReportingSettings.RoutingKey);
        }

        public static void PublishGenerate(IModel channel, ReportGenerateMessage message)
        {
            if (message == null) throw new ArgumentNullException("message");
            Declare(channel);
            var body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(message));
            var props = channel.CreateBasicProperties();
            props.ContentType = "application/json";
            props.DeliveryMode = 2;
            props.MessageId = message.MessageId;
            props.CorrelationId = message.CorrelationId;
            props.Type = message.MessageType ?? "commands.reports.generate";
            channel.BasicPublish(ReportingSettings.ExchangeName, ReportingSettings.RoutingKey, props, body);
        }
    }
}
