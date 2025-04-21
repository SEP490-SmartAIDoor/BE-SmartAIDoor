using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using System.Net.Http;

namespace BusinessLogicLayer.Services
{
    public class MessageQueueService : IMessageQueueService, IDisposable
    {
        private readonly ILogger<MessageQueueService> _logger;
        private readonly IRabbitMQConnectionService _rabbitMQConnectionService;
        private readonly string _trainingQueue;
        private readonly string _clientNotifyQueue;
        private readonly string _aiServiceHealthEndpoint;
        private readonly HttpClient _httpClient;
        private bool _disposed = false;

        public MessageQueueService(
            IConfiguration config,
            ILogger<MessageQueueService> logger,
            IRabbitMQConnectionService rabbitMQConnectionService)
        {
            _logger = logger;
            _rabbitMQConnectionService = rabbitMQConnectionService;
            _trainingQueue = config["RabbitMQ:TrainQueue"];
            _clientNotifyQueue = config["RabbitMQ:ClientNotifyQueue"];
            _aiServiceHealthEndpoint = config["AIService:HealthEndpoint"] ?? "http://ai-training-service:8000/health";
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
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
                using var channel = _rabbitMQConnectionService.CreateChannel();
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
                // Check if connection service is available
                if (_disposed)
                {
                    _logger.LogError("Cannot send message - Service has been disposed");
                    return false;
                }

                using var channel = _rabbitMQConnectionService.CreateChannel();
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
            if (_disposed)
                return;

            try
            {
                _httpClient?.Dispose();
            }
            catch { }

            _disposed = true;
        }
    }
}