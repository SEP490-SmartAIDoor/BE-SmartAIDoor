using BusinessLogicLayer.Models.Requests.EmployeeFaceRequest;
using BusinessLogicLayer.Models.Responses.EmployeeFaceResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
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
        [Authorize(Roles = "EMPLOYEE")]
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

        [HttpGet]
        [Authorize(Roles = "CUSTOMER")]
        public async Task<IActionResult> GetAllEmployeeFacesPaging(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string sortColumn = "CreatedDate",
            [FromQuery] bool sortDescending = true,
            [FromQuery] FaceStatus? status = null,
            [FromQuery] DateTime? validFrom = null,
            [FromQuery] DateTime? validTo = null,
            [FromQuery] Guid? employeeID = null)
        {
            try
            {
                var response = await _employeeFaceService.GetAllEmployeeFacesPagingAsync(
                    pageNumber,
                    pageSize,
                    sortColumn,
                    sortDescending,
                    status,
                    validFrom,
                    validTo,
                    employeeID);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseListResponse<EmployeeFaceResponse>.ErrorResult(
                    ex.Message,
                    new List<string> { ex.ToString() }
                ));
            }
        }

        [HttpPost("{employeeId}/upload")]
        [Authorize(Roles = "EMPLOYEE")]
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

        [HttpGet("{employeeId}/status")]
       // [Authorize(Roles = "EMPLOYEE,CUSTOMER")]
        public async Task<IActionResult> GetEmployeeFacesStatus(Guid employeeId)
        {
            try
            {
                var response = await _employeeFaceService.GetEmployeeFacesStatusAsync(employeeId);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseResponse<EmployeeFacesStatusResponse>.ErrorResult(
                    ex.Message,
                    new List<string> { ex.ToString() }
                ));
            }
        }

        [HttpPost("{employeeId}/approval")]
        [Authorize(Roles = "CUSTOMER")]
        public async Task<IActionResult> ApproveOrDeclineEmployeeFaces(Guid employeeId, [FromBody] EmployeeFaceApprovalRequest request)
        {
            try
            {
                // Kiểm tra hợp lệ của request
                if (request.Status != FaceStatus.Active && request.Status != FaceStatus.Failed)
                {
                    return BadRequest(BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Status must be either Active (approve) or Failed (decline)"
                    ));
                }

                var response = await _employeeFaceService.ApproveOrDeclineEmployeeFacesAsync(employeeId, request.Status, request.DeclineReason);

                if (!response.Success)
                    return BadRequest(response);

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

        /// <summary>
        /// Manual trigger invalidate all expired Employee Faces
        /// </summary>
        [HttpPost("invalidate")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> InvalidateExpiredFaces()
        {
            await _employeeFaceService.InvalidateExpiredFacesAsync();
            return Ok(new
            {
                message = "Đã chạy invalidate expired faces thành công."
            });
        }
    }
}
