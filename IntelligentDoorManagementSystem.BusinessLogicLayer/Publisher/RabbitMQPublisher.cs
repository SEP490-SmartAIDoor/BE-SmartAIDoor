using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace BusinessLogicLayer.Publisher
{
    public class RabbitMQPublisher
    {
        private readonly ILogger<RabbitMQPublisher> _logger;
        private readonly IConfiguration _configuration;
        // TTL cho message: 10 giây (đơn vị: miligiây) được lưu dưới dạng chuỗi
        private readonly string _messageTTL = "10000";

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
            // Ở đây sử dụng exchange kiểu fanout, routingKey để trống
            return PublishToExchange("model.deployment.exchange", "", payload);
        }

        /// <summary>
        /// Publish message đến queue cụ thể với TTL gán cho từng message.
        /// </summary>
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
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
                };

                using var connection = factory.CreateConnection();
                using var channel = connection.CreateModel();

                // Khai báo queue với durable = true (các tham số khác tùy theo cấu hình)
                channel.QueueDeclare(queue: queueName,
                                     durable: true,
                                     exclusive: false,
                                     autoDelete: false,
                                     arguments: null);

                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

                // Tạo thuộc tính cho message và gán TTL cho message (expiration tính theo miligiây)
                var properties = channel.CreateBasicProperties();
                properties.Expiration = _messageTTL; // Message sẽ hết hạn sau 10 giây

                channel.BasicPublish(exchange: "",
                                     routingKey: queueName,
                                     basicProperties: properties,
                                     body: body);

                _logger.LogInformation($"Published message to queue '{queueName}' with payload: {JsonSerializer.Serialize(message)}");

                return true;
            }
            catch (BrokerUnreachableException ex)
            {
                _logger.LogError(ex, $"RabbitMQ broker unreachable when publishing to queue '{queueName}'");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to publish message to queue '{queueName}'");
                return false;
            }
        }

        /// <summary>
        /// Publish message đến exchange với TTL cho từng message.
        /// </summary>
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

                // Khai báo exchange với kiểu fanout và durable = true
                channel.ExchangeDeclare(exchange: exchangeName, type: ExchangeType.Fanout, durable: true);

                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

                // Tạo thuộc tính cho message và gán TTL
                var properties = channel.CreateBasicProperties();
                properties.Expiration = _messageTTL;

                channel.BasicPublish(exchange: exchangeName,
                                     routingKey: routingKey,
                                     basicProperties: properties,
                                     body: body);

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
