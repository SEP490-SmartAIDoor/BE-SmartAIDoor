using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using Microsoft.AspNetCore.Mvc;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [Authorize(Roles = "ADMIN")]
        [HttpGet("overview")]
        public async Task<IActionResult> GetDashboardOverview()
        {
            try
            {
                var response = await _dashboardService.GetDashboardOverviewAsync();
                return Ok(response);
            }
            catch (Exception ex)
            {
                // Giả sử bạn có lớp BaseResponse dùng cho việc định dạng lỗi
                return BadRequest(BaseResponse<DashboardOverviewDto>.ErrorResult(
                    $"Error retrieving dashboard overview: {ex.Message}",
                    new List<string> { ex.ToString() }
                ));
            }
        }
    }
}