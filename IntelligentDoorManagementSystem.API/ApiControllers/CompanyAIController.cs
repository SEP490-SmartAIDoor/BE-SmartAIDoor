using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using IntelligentDoorManagementSystem.API.Hubs;
using System;
using System.Threading.Tasks;
using System.Security.Claims;
using BusinessLogicLayer.ServiceContracts;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/models")]
    public class CompanyAIController : ControllerBase
    {
        private readonly IHubContext<AITrainingHub> _hubContext;
        private readonly ICompanyAIService _companyAIService;

        public CompanyAIController(
            IHubContext<AITrainingHub> hubContext,
            ICompanyAIService companyAIService)
        {
            _hubContext = hubContext;
            _companyAIService = companyAIService;
        }

        [HttpPost("{companyId}/train")]
        [Authorize(Roles = "CUSTOMER")]
        public async Task<IActionResult> StartTraining(Guid companyId)
        {
            try
            {
                // Get current user ID
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return Unauthorized(new { success = false, message = "User not authenticated" });
                }

                // Start the training process using service
                var result = await _companyAIService.StartTrainingAsync(companyId, Guid.Parse(currentUserId));

                if (!result.Success)
                {
                    return BadRequest(new { success = false, message = result.Message });
                }

                // Send SignalR notification to Python service
                await _hubContext.Clients.All.SendAsync("StartTraining", companyId.ToString());

                return Ok(new
                {
                    success = true,
                    message = result.Message,
                    companyModelId = result.CompanyModelId
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpGet("{companyId}/models")]
        [Authorize(Roles = "CUSTOMER")]
        public async Task<IActionResult> GetCompanyModels(Guid companyId)
        {
            try
            {
                // Get current user ID
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return Unauthorized(new { success = false, message = "User not authenticated" });
                }

                // Get models from service
                var result = await _companyAIService.GetCompanyModelsAsync(companyId, Guid.Parse(currentUserId));

                if (!result.Success)
                {
                    return BadRequest(new { success = false, message = result.Message });
                }

                return Ok(new { success = true, data = result.Data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpGet("{companyId}/training-status")]
        [Authorize(Roles = "CUSTOMER")]
        public async Task<IActionResult> GetTrainingStatus(Guid companyId)
        {
            try
            {
                // Get current user ID
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return Unauthorized(new { success = false, message = "User not authenticated" });
                }

                // Get training status from service
                var result = await _companyAIService.GetTrainingStatusAsync(companyId, Guid.Parse(currentUserId));

                if (!result.Success)
                {
                    return BadRequest(new { success = false, message = result.Message });
                }

                return Ok(new { success = true, data = result.Data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }
    }
}