using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client.Events;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using BusinessLogicLayer.Models.Training;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.DependencyInjection;
using System.Threading;

namespace BusinessLogicLayer.Services
{
    public class TrainingResultListenerService : BackgroundService
    {
        private readonly IModel _channel;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TrainingResultListenerService> _logger;
        private readonly string _queueName;

        public TrainingResultListenerService(
            IServiceProvider serviceProvider,
            IConfiguration config,
            ILogger<TrainingResultListenerService> logger,
            IRabbitMQConnectionService rabbitMQConnectionService)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _queueName = config["RabbitMQ:ClientNotifyQueue"];

            // Use the shared connection service
            _channel = rabbitMQConnectionService.CreateChannel();
            _channel.QueueDeclare(queue: _queueName, durable: true, exclusive: false, autoDelete: false);

            _logger.LogInformation($"Configured RabbitMQ consumer for queue: {_queueName}");
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var consumer = new EventingBasicConsumer(_channel);

            consumer.Received += async (model, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);
                    _logger.LogInformation($"Received message: {message}");

                    // Tùy chọn deserialize với cấu hình case-insensitive
                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    };

                    var result = JsonSerializer.Deserialize<TrainingResultMessage>(message, options);

                    using var scope = _serviceProvider.CreateScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<ICompanyAIService>();

                    if (result != null && result.Result != null)
                    {
                        _logger.LogInformation($"Processing message for company: {result.CompanyId}, Error: {(result.Result.Error != null ? "Yes" : "No")}, ModelPath: {result.Result.ModelPath}");

                        if (!string.IsNullOrEmpty(result.Result.Error))
                        {
                            // Handle training error
                            _logger.LogWarning($"Training error for company {result.CompanyId}: {result.Result.Error}");
                            await aiService.HandleTrainingErrorAsync(result.CompanyId.ToString(), result.Result.Error);
                        }
                        else if (!string.IsNullOrEmpty(result.Result.ModelPath))
                        {
                            // Convert result back to string JSON to pass to CompleteTrainingAsync
                            var trainingResultJson = JsonSerializer.Serialize(new
                            {
                                ModelId = result.Result.ModelId,
                                ModelVersion = result.Result.ModelVersion,
                                ModelPath = result.Result.ModelPath,
                                Metrics = result.Result.Metrics ?? new Dictionary<string, object>(),
                                TotalFacesCount = result.Result.TotalFacesCount,
                                TotalEmployeesCount = result.Result.TotalEmployeesCount,
                                FaceResults = result.Result.FaceResults ?? new List<object>(),
                                PartiallyFailed = result.Result.PartiallyFailed,
                                FailedEmployees = result.Result.FailedEmployees ?? new List<string>()
                            });

                            _logger.LogInformation($"Completing training for company {result.CompanyId}");
                            await aiService.CompleteTrainingAsync(result.CompanyId, trainingResultJson);
                        }
                        else
                        {
                            _logger.LogWarning($"Received message without error or model path: {message}");
                            // Acknowledge the message but log a warning
                            _channel.BasicAck(ea.DeliveryTag, false);
                            return;
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"Invalid message format received: {message}");
                    }

                    _channel.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing training result");
                    // Retry the message if it's a processing error
                    _channel.BasicNack(ea.DeliveryTag, false, true);
                }
            };

            _channel.BasicConsume(queue: _queueName, autoAck: false, consumer: consumer);
            return Task.CompletedTask;
        }

        public override void Dispose()
        {
            try
            {
                if (_channel != null && _channel.IsOpen)
                {
                    _channel.Close();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error closing RabbitMQ channel in TrainingResultListenerService");
            }
            finally
            {
                base.Dispose();
            }
        }
    }
}