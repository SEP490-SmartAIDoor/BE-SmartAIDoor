using System;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace BusinessLogicLayer.Publisher
{
    public class RabbitMQPublisher : IDisposable
    {
        private readonly ILogger<RabbitMQPublisher> _logger;
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly string _messageTTL;

        public RabbitMQPublisher(ILogger<RabbitMQPublisher> logger, IConfiguration configuration)
        {
            _logger = logger;
            _messageTTL = "10000"; // 10s

            var factory = new ConnectionFactory
            {
                HostName = configuration["RabbitMQ:Hostname"],
                UserName = configuration["RabbitMQ:Username"],
                Password = configuration["RabbitMQ:Password"],
                Port = int.Parse(configuration["RabbitMQ:Port"]),
                AutomaticRecoveryEnabled = true,                 // tự động recover
                TopologyRecoveryEnabled = true,                 // tự động redeclare queue/exchange
                NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
                RequestedHeartbeat = TimeSpan.FromSeconds(10)
            };

            // Tạo 1 connection duy nhất
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            // Declare queue/exchange một lần duy nhất
            _channel.QueueDeclare(
                queue: "ai_training_requests",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);

            _channel.QueueDeclare(
                queue: "ai_training_completed",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);

            _channel.ExchangeDeclare(
                exchange: "model.deployment.exchange",
                type: ExchangeType.Fanout,
                durable: true);
        }

        public bool PublishTrainingRequest(Guid companyId, string modelVersion, Guid modelId)
        {
            var payload = new { CompanyId = companyId, ModelVersion = modelVersion, ModelId = modelId };
            return Publish(exchange: "", routingKey: "ai_training_requests", message: payload);
        }

        public bool PublishTrainingCompleted(Guid companyId, Guid modelId)
        {
            var payload = new { CompanyId = companyId, ModelId = modelId };
            return Publish(exchange: "", routingKey: "ai_training_completed", message: payload);
        }

        public bool PublishModelDeployed(Guid companyId, Guid modelId)
        {
            var payload = new { CompanyId = companyId, ModelId = modelId };
            return Publish(exchange: "model.deployment.exchange", routingKey: "", message: payload);
        }

        private bool Publish(string exchange, string routingKey, object message)
        {
            try
            {
                var json = JsonSerializer.Serialize(message);
                var body = Encoding.UTF8.GetBytes(json);

                var props = _channel.CreateBasicProperties();
                props.Persistent = true;
                props.Expiration = _messageTTL;

                _channel.BasicPublish(
                    exchange: exchange,
                    routingKey: routingKey,
                    basicProperties: props,
                    body: body);

                _logger.LogInformation(
                    "Published to {Exchange}/{RoutingKey}: {Payload}",
                    exchange, routingKey, json);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to publish to {Exchange}/{RoutingKey}",
                    exchange, routingKey);
                return false;
            }
        }

        public void Dispose()
        {
            try { _channel?.Close(); } catch { }
            try { _connection?.Close(); } catch { }
        }
    }
}
