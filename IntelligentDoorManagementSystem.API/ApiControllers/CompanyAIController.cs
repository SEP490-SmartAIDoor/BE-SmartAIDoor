using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.StaticFiles;
using System;
using System.IO;
using System.Threading.Tasks;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using BusinessLogicLayer.Events;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/models")]
    public class CompanyAIController : ControllerBase
    {
        private readonly ICompanyAIService _companyAIService;
        private readonly ILogger<CompanyAIController> _logger;
        private readonly IConfiguration _configuration;

        public CompanyAIController(
            ICompanyAIService companyAIService,
            ILogger<CompanyAIController> logger,
            IConfiguration configuration)
        {
            _companyAIService = companyAIService;
            _logger = logger;
            _configuration = configuration;
        }

        [HttpPost("{companyId}/train")]
        [Authorize(Roles = "CUSTOMER,ADMIN")]
        public async Task<IActionResult> StartTraining(Guid companyId, [FromBody] TrainingRequestDto request)
        {
            try
            {
                _logger.LogInformation($"Received request to start training for company {companyId}");

                // Start the training process using service
                var result = await _companyAIService.StartTrainingAsync(companyId, request.ModelVersion);

                if (!result.Success)
                {
                    return BadRequest(new { success = false, message = result.Message });
                }

                // await _trainingHubContext.Clients.All.SendAsync("StartTraining", companyId.ToString(), request.ModelVersion, result.CompanyModelId);
                // _logger.LogInformation($"Sent StartTraining notification via SignalR for company {companyId} with model ID {result.CompanyModelId}");

                return Ok(new
                {
                    success = true,
                    message = result.Message,
                    companyModelId = result.CompanyModelId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error starting training for company {companyId}");
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpGet("{companyId}/company")]
        [Authorize(Roles = "CUSTOMER,ADMIN")]
        public async Task<IActionResult> GetCompanyModels(Guid companyId)
        {
            try
            {
                _logger.LogInformation($"Retrieving models for company {companyId}");

                // Get models from service
                var result = await _companyAIService.GetCompanyModelsAsync(companyId);

                if (!result.Success)
                {
                    return BadRequest(new { success = false, message = result.Message });
                }

                return Ok(new { success = true, data = result.Data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting models for company {companyId}");
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpGet("{companyId}/training-status")]
        [Authorize(Roles = "CUSTOMER,ADMIN")]
        public async Task<IActionResult> GetTrainingStatus(Guid companyId)
        {
            try
            {
                _logger.LogInformation($"Retrieving training status for company {companyId}");

                // Get training status from service
                var result = await _companyAIService.GetTrainingStatusAsync(companyId);

                if (!result.Success)
                {
                    return BadRequest(new { success = false, message = result.Message });
                }

                return Ok(new { success = true, data = result.Data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting training status for company {companyId}");
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpPost("{companyId}/models/{modelId}/deploy")]
        [Authorize(Roles = "CUSTOMER,ADMIN")]
        public async Task<IActionResult> DeployModel(Guid companyId, Guid modelId)
        {
            try
            {
                _logger.LogInformation($"Received request to deploy model {modelId} for company {companyId}");

                // Deploy model through service
                var result = await _companyAIService.DeployModelAsync(companyId, modelId);

                if (!result.Success)
                {
                    return BadRequest(new { success = false, message = result.Message });
                }

                // Send SignalR notification to devices to update their model
                // await _modelUpdateHubContext.Clients.All.SendAsync("ModelDeployment", companyId.ToString(), modelId.ToString());
                // _logger.LogInformation($"Sent ModelDeployment notification via SignalR for company {companyId}, model {modelId}");

                return Ok(new
                {
                    success = true,
                    message = result.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deploying model {modelId} for company {companyId}");
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpGet("download/{modelId}")]
        [AllowAnonymous] // Cho phép truy cập mà không cần xác thực để Raspberry Pi có thể tải model
        public async Task<IActionResult> DownloadModel(Guid modelId)
        {
            try
            {
                _logger.LogInformation($"Received request to download model {modelId}");

                // Gọi service để lấy thông tin và file model
                var result = await _companyAIService.GetModelFileAsync(modelId);

                if (!result.Success || result.FileData == null)
                {
                    return NotFound(new { success = false, message = result.Message });
                }

                // Xác định loại MIME
                var provider = new FileExtensionContentTypeProvider();
                if (!provider.TryGetContentType(result.FileName, out var contentType))
                {
                    contentType = "application/octet-stream";
                }

                _logger.LogInformation($"Returning model file: {result.FileName}");

                // Trả về file
                return File(result.FileData, contentType, result.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error downloading model {modelId}");
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpGet("{modelId}/info")]
        [AllowAnonymous] // Cho phép truy cập mà không cần xác thực để Raspberry Pi có thể lấy thông tin model
        public async Task<IActionResult> GetModelInfo(Guid modelId)
        {
            try
            {
                _logger.LogInformation($"Received request to get model info for {modelId}");

                // Gọi service để lấy thông tin model
                var result = await _companyAIService.GetModelInfoAsync(modelId);

                if (!result.Success)
                {
                    return NotFound(new { success = false, message = result.Message });
                }

                return Ok(new { success = true, data = result.Data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting model info for {modelId}");
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpPost("{companyId}/retry-training")]
        [Authorize(Roles = "CUSTOMER,ADMIN")]
        public async Task<IActionResult> RetryTraining(Guid companyId)
        {
            try
            {
                _logger.LogInformation($"Received request to retry training for company {companyId}");

                var result = await _companyAIService.RetryTrainingAsync(companyId, "1.0");

                if (!result.Success)
                {
                    return BadRequest(new { success = false, message = result.Message });
                }

                return Ok(new
                {
                    success = true,
                    message = result.Message,
                    companyModelId = result.CompanyModelId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrying training for company {companyId}");
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpPut("{modelId}")]
        [Authorize(Roles = "CUSTOMER,ADMIN")]
        public async Task<IActionResult> UpdateModelInfo(Guid modelId, [FromBody] UpdateModelInfoRequest request)
        {
            var result = await _companyAIService.UpdateModelInfoAsync(modelId, request.ModelName, request.ModelVersion);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }
    }

    public class TrainingRequestDto
    {
        public string ModelVersion { get; set; } = "1.0";
    }

    public class UpdateModelInfoRequest
    {
        public string ModelName { get; set; } = string.Empty;
        public string ModelVersion { get; set; } = string.Empty;
    }
}