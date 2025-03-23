using BusinessLogicLayer.Events;
using Microsoft.AspNetCore.SignalR;
using IntelligentDoorManagementSystem.API.Hubs;
using BusinessLogicLayer.ServiceContracts;

namespace IntelligentDoorManagementSystem.API.Services
{
    public class TrainingNotificationService : BackgroundService
    {
        private readonly ITrainingEventService _trainingEventService;
        private readonly IHubContext<AITrainingHub> _trainingHubContext;
        private readonly IHubContext<ModelUpdateHub> _modelUpdateHubContext;
        private readonly ILogger<TrainingNotificationService> _logger;

        public TrainingNotificationService(
            ITrainingEventService trainingEventService,
            IHubContext<AITrainingHub> trainingHubContext,
            IHubContext<ModelUpdateHub> modelUpdateHubContext,
            ILogger<TrainingNotificationService> logger)
        {
            _trainingEventService = trainingEventService;
            _trainingHubContext = trainingHubContext;
            _modelUpdateHubContext = modelUpdateHubContext;
            _logger = logger;

            // Subscribe to events
            _trainingEventService.TrainingStarted += OnTrainingStarted;
            _trainingEventService.TrainingCompleted += OnTrainingCompleted;
            _trainingEventService.ModelDeployed += OnModelDeployed;

            _logger.LogInformation("TrainingNotificationService has subscribed to training events");
        }

        private async void OnTrainingStarted(object sender, TrainingStartedEventArgs e)
        {
            try
            {
                _logger.LogInformation($"TrainingNotificationService: Received TrainingStarted event for company {e.CompanyId}, model ID {e.ModelId}");

                if (e.ModelId.HasValue)
                {
                    // Send notification to all clients via SignalR
                    await _trainingHubContext.Clients.All.SendAsync(
                        "StartTraining",
                        e.CompanyId.ToString(),
                        e.ModelVersion,
                        e.ModelId.Value.ToString()
                    );

                    _logger.LogInformation($"TrainingNotificationService: Sent StartTraining notification via SignalR for company {e.CompanyId}, model ID {e.ModelId}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"TrainingNotificationService: Error handling TrainingStarted event for company {e.CompanyId}");
            }
        }

        private async void OnTrainingCompleted(object sender, TrainingCompletedEventArgs e)
        {
            try
            {
                _logger.LogInformation($"TrainingNotificationService: Received TrainingCompleted event for company {e.CompanyId}, model ID {e.ModelId}");

                // Send notification to all clients via SignalR
                await _trainingHubContext.Clients.All.SendAsync(
                    "TrainingCompleted",
                    e.CompanyId.ToString(),
                    e.ModelId.ToString()
                );

                _logger.LogInformation($"TrainingNotificationService: Sent TrainingCompleted notification via SignalR for company {e.CompanyId}, model ID {e.ModelId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"TrainingNotificationService: Error handling TrainingCompleted event for company {e.CompanyId}");
            }
        }

        private async void OnModelDeployed(object sender, ModelDeployedEventArgs e)
        {
            try
            {
                _logger.LogInformation($"TrainingNotificationService: Received ModelDeployed event for company {e.CompanyId}, model ID {e.ModelId}");

                // Send notification to all clients via SignalR
                await _modelUpdateHubContext.Clients.All.SendAsync(
                    "ModelDeployment",
                    e.CompanyId.ToString(),
                    e.ModelId.ToString()
                );

                _logger.LogInformation($"TrainingNotificationService: Sent ModelDeployment notification via SignalR for company {e.CompanyId}, model ID {e.ModelId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"TrainingNotificationService: Error handling ModelDeployed event for company {e.CompanyId}");
            }
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // This background service just needs to stay alive to handle events
            return Task.CompletedTask;
        }

        public override void Dispose()
        {
            // Unsubscribe from events to prevent memory leaks
            _trainingEventService.TrainingStarted -= OnTrainingStarted;
            _trainingEventService.TrainingCompleted -= OnTrainingCompleted;
            _trainingEventService.ModelDeployed -= OnModelDeployed;

            base.Dispose();
        }
    }
}