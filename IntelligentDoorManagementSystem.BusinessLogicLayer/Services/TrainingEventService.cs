using BusinessLogicLayer.Events;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Logging;
using System;

namespace BusinessLogicLayer.Services
{
    /// <summary>
    /// Dịch vụ quản lý sự kiện training
    /// </summary>
    public class TrainingEventService : ITrainingEventService
    {
        private readonly ILogger<TrainingEventService> _logger;

        public event EventHandler<TrainingStartedEventArgs> TrainingStarted;
        public event EventHandler<TrainingCompletedEventArgs> TrainingCompleted;
        public event EventHandler<ModelDeployedEventArgs> ModelDeployed;

        public TrainingEventService(ILogger<TrainingEventService> logger)
        {
            _logger = logger;
        }

        public void RaiseTrainingStarted(Guid companyId, string modelVersion, Guid? modelId)
        {
            try
            {
                _logger.LogInformation($"Raising TrainingStarted event for company {companyId}, model version {modelVersion}, model ID {modelId}");
                TrainingStarted?.Invoke(this, new TrainingStartedEventArgs(companyId, modelVersion, modelId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error raising TrainingStarted event for company {companyId}");
            }
        }

        public void RaiseTrainingCompleted(Guid companyId, Guid modelId)
        {
            try
            {
                _logger.LogInformation($"Raising TrainingCompleted event for company {companyId}, model ID {modelId}");
                TrainingCompleted?.Invoke(this, new TrainingCompletedEventArgs(companyId, modelId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error raising TrainingCompleted event for company {companyId}");
            }
        }

        public void RaiseModelDeployed(Guid companyId, Guid modelId)
        {
            try
            {
                _logger.LogInformation($"Raising ModelDeployed event for company {companyId}, model ID {modelId}");
                ModelDeployed?.Invoke(this, new ModelDeployedEventArgs(companyId, modelId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error raising ModelDeployed event for company {companyId}");
            }
        }
    }
}