using BusinessLogicLayer.Models.Requests.EmployeeFaceRequest;
using BusinessLogicLayer.Models.Responses.EmployeeFaceResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmployeeFaceController : ControllerBase
    {
        private readonly IEmployeeFaceService _employeeFaceService;

        public EmployeeFaceController(IEmployeeFaceService employeeFaceService)
        {
            _employeeFaceService = employeeFaceService;
        }

        [HttpGet("{employeeId}")]
        [Authorize(Roles = "CUSTOMER")]
        public async Task<IActionResult> GetEmployeeFaces(Guid employeeId)
        {
            try
            {
                var response = await _employeeFaceService.GetEmployeeFacesAsync(employeeId);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                    ex.Message,
                    new List<string> { ex.ToString() }
                ));
            }
        }

        [HttpPost("{employeeId}/upload")]
        [Authorize(Roles = "CUSTOMER")]
        public async Task<IActionResult> UploadEmployeeFaces(Guid employeeId, [FromForm] EmployeeFaceUploadRequest request)
        {
            try
            {
                var response = await _employeeFaceService.UploadEmployeeFacesAsync(employeeId, request);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                    ex.Message,
                    new List<string> { ex.ToString() }
                ));
            }
        }

        [HttpPut("{faceId}/status")]
        public async Task<IActionResult> UpdateFaceStatus(Guid faceId, [FromBody] UpdateFaceStatusRequest request)
        {
            var response = await _employeeFaceService.UpdateFaceStatusAsync(faceId, request.Status);
            if (!response.Success)
                return BadRequest(response.Message);
            return Ok(response);
        }
    }
}
