using BusinessLogicLayer.ServiceContracts;
using Hangfire;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Services
{
    public class AutoDeploymentService
    {
        private readonly ILogger<AutoDeploymentService> _logger;
        private readonly ICompanyAIService _companyAIService;

        public AutoDeploymentService(
            ILogger<AutoDeploymentService> logger,
            ICompanyAIService companyAIService)
        {
            _logger = logger;
            _companyAIService = companyAIService;
        }

        [AutomaticRetry(Attempts = 0)]
        public async Task DeployLatestModel(Guid companyId, Guid modelId)
        {
            try
            {
                _logger.LogInformation($"Auto-deploying model {modelId} for company {companyId}");

                // Triển khai model - không cần xác thực user ở đây
                var result = await _companyAIService.DeployModelAsync(companyId, modelId);

                if (result.Success)
                {
                    _logger.LogInformation($"Model {modelId} auto-deployed successfully for company {companyId}");
                }
                else
                {
                    _logger.LogWarning($"Failed to auto-deploy model {modelId} for company {companyId}: {result.Message}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error auto-deploying model {modelId} for company {companyId}");
            }
        }
    }
}