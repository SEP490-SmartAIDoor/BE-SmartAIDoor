using System;
using System.Text;
using System.Text.Json;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace BusinessLogicLayer.Publisher
{
    public class RabbitMQPublisher : IDisposable
    {
        private readonly ILogger<RabbitMQPublisher> _logger;
        private readonly IRabbitMQConnectionService _rabbitMQConnectionService;
        private readonly IModel _channel;
        private readonly string _messageTTL;
        private bool _disposed = false;

        public RabbitMQPublisher(
            ILogger<RabbitMQPublisher> logger,
            IConfiguration configuration,
            IRabbitMQConnectionService rabbitMQConnectionService)
        {
            _logger = logger;
            _rabbitMQConnectionService = rabbitMQConnectionService;
            _messageTTL = "10000"; // 10s

            // Create channel from the shared connection
            _channel = _rabbitMQConnectionService.CreateChannel();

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

            _logger.LogInformation("RabbitMQPublisher initialized with shared connection");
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
            if (_disposed)
            {
                _logger.LogError("Cannot publish - Publisher has been disposed");
                return false;
            }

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
            if (_disposed)
                return;

            try
            {
                if (_channel != null && _channel.IsOpen)
                {
                    _channel.Close();
                    _logger.LogInformation("RabbitMQ channel closed in RabbitMQPublisher");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error closing RabbitMQ channel in RabbitMQPublisher");
            }

            _disposed = true;
        }
    }
}