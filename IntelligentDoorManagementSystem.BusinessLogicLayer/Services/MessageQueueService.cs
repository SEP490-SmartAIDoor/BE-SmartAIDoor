using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using System.Net.Http;

namespace BusinessLogicLayer.Services
{
    public class MessageQueueService : IMessageQueueService, IDisposable
    {
        private readonly ILogger<MessageQueueService> _logger;
        private readonly IConnection _connection;
        private readonly ConnectionFactory _factory;
        private readonly string _trainingQueue;
        private readonly string _clientNotifyQueue;
        private readonly string _aiServiceHealthEndpoint;
        private readonly HttpClient _httpClient;

        public MessageQueueService(IConfiguration config, ILogger<MessageQueueService> logger)
        {
            _logger = logger;
            _trainingQueue = config["RabbitMQ:TrainQueue"];
            _clientNotifyQueue = config["RabbitMQ:ClientNotifyQueue"];
            _aiServiceHealthEndpoint = config["AIService:HealthEndpoint"] ?? "http://ai-training-service:8000/health";

            _factory = new ConnectionFactory
            {
                HostName = config["RabbitMQ:Hostname"],
                Port = int.Parse(config["RabbitMQ:Port"]),
                UserName = config["RabbitMQ:Username"],
                Password = config["RabbitMQ:Password"],
                AutomaticRecoveryEnabled = true,
                TopologyRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
                RequestedHeartbeat = TimeSpan.FromSeconds(10)
            };

            try
            {
                _connection = _factory.CreateConnection();
                _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to establish RabbitMQ connection on service startup");
                throw;
            }
        }

        public async Task<bool> IsAIServiceAvailableAsync()
        {
            try
            {
                // Approach 1: Health check endpoint
                var response = await _httpClient.GetAsync(_aiServiceHealthEndpoint);
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }
                _logger.LogWarning("AI Service health check failed with status: {Status}", response.StatusCode);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AI Service appears to be offline");
                return false;
            }
        }

        public async Task<bool> CheckQueueHasConsumersAsync()
        {
            try
            {
                using var channel = _connection.CreateModel();
                var queueDeclare = channel.QueueDeclarePassive(_trainingQueue);

                // Check if there are consumers for this queue
                bool hasConsumers = queueDeclare.ConsumerCount > 0;
                if (!hasConsumers)
                {
                    _logger.LogWarning("No consumers detected for queue: {Queue}", _trainingQueue);
                }

                return hasConsumers;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to check queue consumers");
                return false;
            }
        }

        public async Task<bool> SendTrainingRequestAsync(object message)
        {
            // First check if AI Service is available
            if (!await IsAIServiceAvailableAsync())
            {
                _logger.LogError("Cannot send training request - AI Training Service is offline");
                return false;
            }

            // Then check if there are consumers
            if (!await CheckQueueHasConsumersAsync())
            {
                _logger.LogError("Cannot send training request - No consumers for the training queue");
                return false;
            }

            return SendMessage(_trainingQueue, message);
        }

        public bool SendClientNotify(object message)
            => SendMessage(_clientNotifyQueue, message);

        private bool SendMessage(string queue, object message)
        {
            try
            {
                if (_connection == null || !_connection.IsOpen)
                {
                    _logger.LogError("Cannot send message - RabbitMQ connection is not available");
                    return false;
                }

                using var channel = _connection.CreateModel();
                channel.QueueDeclare(
                    queue: queue,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null);

                var json = JsonSerializer.Serialize(message);
                var body = Encoding.UTF8.GetBytes(json);
                var props = channel.CreateBasicProperties();
                props.Persistent = true;

                channel.BasicPublish(
                    exchange: "",
                    routingKey: queue,
                    basicProperties: props,
                    body: body);

                _logger.LogInformation("Successfully published message to queue: {Queue}", queue);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send message to queue: {Queue}", queue);
                return false;
            }
        }

        public void Dispose()
        {
            try { _connection?.Close(); } catch { }
            _httpClient?.Dispose();
        }
    }
}