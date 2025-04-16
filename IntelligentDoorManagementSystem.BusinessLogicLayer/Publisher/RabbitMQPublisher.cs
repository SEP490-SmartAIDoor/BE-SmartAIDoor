using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using System;
using System.Text;
using System.Text.Json;

namespace BusinessLogicLayer.Publisher
{
    public class RabbitMQPublisher
    {
        private readonly ILogger<RabbitMQPublisher> _logger;
        private readonly IConfiguration _configuration;

        public RabbitMQPublisher(ILogger<RabbitMQPublisher> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public bool PublishTrainingRequest(Guid companyId, string modelVersion, Guid modelId)
        {
            var payload = new
            {
                CompanyId = companyId,
                ModelVersion = modelVersion,
                ModelId = modelId
            };
            return Publish("ai_training_requests", payload);
        }

        public bool PublishTrainingCompleted(Guid companyId, Guid modelId)
        {
            var payload = new
            {
                CompanyId = companyId,
                ModelId = modelId
            };
            return Publish("ai_training_completed", payload);
        }

        public bool PublishModelDeployed(Guid companyId, Guid modelId)
        {
            var payload = new
            {
                CompanyId = companyId,
                ModelId = modelId
            };
            return PublishToExchange("model.deployment.exchange", "", payload);
        }

        private bool Publish(string queueName, object message)
        {
            try
            {
                var factory = new ConnectionFactory()
                {
                    HostName = _configuration["RabbitMQ:Hostname"],
                    UserName = _configuration["RabbitMQ:Username"],
                    Password = _configuration["RabbitMQ:Password"],
                    Port = int.Parse(_configuration["RabbitMQ:Port"]),
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5) // Thêm timeout để không đợi quá lâu
                };

                using var connection = factory.CreateConnection();
                using var channel = connection.CreateModel();

                channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);

                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

                channel.BasicPublish(exchange: "", routingKey: queueName, basicProperties: null, body: body);

                _logger.LogInformation($"Published message to {queueName}: {JsonSerializer.Serialize(message)}");

                return true;
            }
            catch (BrokerUnreachableException ex)
            {
                _logger.LogError(ex, $"RabbitMQ broker unreachable when publishing to {queueName}");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to publish message to {queueName}");
                return false;
            }
        }

        private bool PublishToExchange(string exchangeName, string routingKey, object message)
        {
            try
            {
                var factory = new ConnectionFactory()
                {
                    HostName = _configuration["RabbitMQ:Hostname"],
                    UserName = _configuration["RabbitMQ:Username"],
                    Password = _configuration["RabbitMQ:Password"],
                    Port = int.Parse(_configuration["RabbitMQ:Port"]),
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
                };

                using var connection = factory.CreateConnection();
                using var channel = connection.CreateModel();

                // Khai báo exchange, ví dụ kiểu fanout
                channel.ExchangeDeclare(exchange: exchangeName, type: ExchangeType.Fanout, durable: true);

                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

                // Publish message lên exchange với routing key (rỗng ở fanout)
                channel.BasicPublish(exchange: exchangeName, routingKey: routingKey, basicProperties: null, body: body);

                _logger.LogInformation($"Published message to exchange '{exchangeName}' with payload: {JsonSerializer.Serialize(message)}");

                return true;
            }
            catch (BrokerUnreachableException ex)
            {
                _logger.LogError(ex, $"RabbitMQ broker unreachable when publishing to exchange '{exchangeName}'");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to publish message to exchange '{exchangeName}'");
                return false;
            }
        }
    }
}