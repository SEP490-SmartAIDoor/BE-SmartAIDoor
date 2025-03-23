using Microsoft.AspNetCore.SignalR;
using System;
using System.Threading.Tasks;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Logging;

namespace IntelligentDoorManagementSystem.API.Hubs
{
    public class AITrainingHub : Hub
    {
        private readonly ICompanyAIService _companyAIService;
        private readonly ILogger<AITrainingHub> _logger;

        public AITrainingHub(
            ICompanyAIService companyAIService,
            ILogger<AITrainingHub> logger)
        {
            _companyAIService = companyAIService;
            _logger = logger;
        }

        public async Task StartTraining(string companyId, string modelVersion, string modelId)
        {
            try
            {
                _logger.LogInformation($"StartTraining called via SignalR for company: {companyId}, model version: {modelVersion}, model ID: {modelId}");

                // Notify all clients that training has started, now including modelId
                await Clients.All.SendAsync("StartTraining", companyId, modelVersion, modelId);
                await Clients.Caller.SendAsync("TrainingStarted", $"Training started for company {companyId} with model version {modelVersion} and model ID {modelId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error starting training for company {companyId}");
                await Clients.Caller.SendAsync("TrainingError", companyId, $"Error: {ex.Message}");
            }
        }

        // Remaining methods stay the same
        public async Task UpdateTrainingProgress(string companyId, int progress)
        {
            await _companyAIService.UpdateTrainingProgressAsync(companyId, progress);
            await Clients.All.SendAsync("TrainingProgress", companyId, progress);
        }

        public async Task CompleteTraining(string companyId, string trainingResult)
        {
            try
            {
                _logger.LogInformation($"Training completed for company {companyId}");
                // Update database through service
                var success = await _companyAIService.CompleteTrainingAsync(companyId, trainingResult);
                if (success)
                {
                    // Notify clients about completion
                    await Clients.All.SendAsync("TrainingCompleted", companyId, trainingResult);
                }
                else
                {
                    await Clients.All.SendAsync("TrainingError", companyId, "Failed to update training results in database");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error completing training for company {companyId}");
                await Clients.All.SendAsync("TrainingError", companyId, $"Error completing training: {ex.Message}");
            }
        }

        public async Task TrainingError(string companyId, string errorMessage)
        {
            _logger.LogError($"Training error for company {companyId}: {errorMessage}");
            // Update database through service
            await _companyAIService.HandleTrainingErrorAsync(companyId, errorMessage);
            // Notify clients about error
            await Clients.All.SendAsync("TrainingError", companyId, errorMessage);
        }
    }
}