using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client.Events;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using BusinessLogicLayer.Models.Training;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessLogicLayer.Services
{
    public class TrainingResultListenerService : BackgroundService
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TrainingResultListenerService> _logger;
        private readonly string _queueName;

        public TrainingResultListenerService(IServiceProvider serviceProvider, IConfiguration config, ILogger<TrainingResultListenerService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _queueName = config["RabbitMQ:ClientNotifyQueue"];

            var factory = new ConnectionFactory()
            {
                HostName = config["RabbitMQ:Hostname"],
                Port = int.Parse(config["RabbitMQ:Port"]),
                UserName = config["RabbitMQ:Username"],
                Password = config["RabbitMQ:Password"]
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            _channel.QueueDeclare(queue: _queueName, durable: true, exclusive: false, autoDelete: false);

            _logger.LogInformation($"Connecting to RabbitMQ at {factory.HostName}:{factory.Port} as {factory.UserName}");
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

                    var result = JsonSerializer.Deserialize<TrainingResultMessage>(message);

                    using var scope = _serviceProvider.CreateScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<ICompanyAIService>();

                    if (!string.IsNullOrEmpty(result?.Result?.Error))
                    {
                        // Handle training error
                        await aiService.HandleTrainingErrorAsync(result.CompanyId.ToString(), result.Result.Error);
                    }
                    else if (!string.IsNullOrEmpty(result?.Result?.ModelPath))
                    {
                        // Convert result back to string JSON to pass to CompleteTrainingAsync
                        var trainingResultJson = JsonSerializer.Serialize(new
                        {
                            ModelVersion = result.Result.ModelVersion,
                            ModelPath = result.Result.ModelPath,
                            Metrics = JsonSerializer.Serialize(result.Result.Metrics ?? new Dictionary<string, object>()),
                            TotalFacesCount = result.Result.TotalFacesCount,
                            TotalEmployeesCount = result.Result.TotalEmployeesCount,
                            FaceResults = new List<object>()
                        });

                        await aiService.CompleteTrainingAsync(result.CompanyId, trainingResultJson);
                    }

                    _channel.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing training result");
                    _channel.BasicNack(ea.DeliveryTag, false, true);
                }
            };

            _channel.BasicConsume(queue: _queueName, autoAck: false, consumer: consumer);
            return Task.CompletedTask;
        }
    }

}
