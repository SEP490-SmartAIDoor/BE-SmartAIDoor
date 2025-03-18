using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.EmployeeRequest;
using BusinessLogicLayer.Models.Responses.EmployeeResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeeController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet("company/{companyId}")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> GetEmployees(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromRoute] Guid companyId = default)
    {
        try
        {
            var response = await _employeeService.GetEmployeesByCompanyIdAsync(pageNumber, pageSize, sortBy,
                sortDirection, searchTerm, companyId);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseListResponse<EmployeeResponseModel>.ErrorResult(
                $"Error retrieving employees: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetEmployeeDetail(Guid id)
    {
        try
        {
            var response = await _employeeService.GetByIdAsync(id);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeDetailResponse>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPost]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> CreateEmployee([FromBody] EmployeeCreateOrUpdateRequest request)
    {
        try
        {
            var response = await _employeeService.CreateEmployeeAsync(request);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeDetailResponse>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> UpdateEmployee(Guid id, [FromBody] EmployeeCreateOrUpdateRequest request)
    {
        try
        {
            var response = await _employeeService.UpdateEmployeeAsync(id, request);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeDetailResponse>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> DeleteEmployee(Guid id)
    {
        try
        {
            var response = await _employeeService.DeleteEmployeeAsync(id);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<string>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPost("check-access")]
    public async Task<IActionResult> CheckEmployeeAccess([FromBody] EmployeeAccessRequest request)
    {
        try
        {
            var response = await _employeeService.CheckEmployeeAccessAsync(request.EmployeeId, request.GateId, request.AccessType);

            if (!response.Success)
            {
                // In this case, we still return 200 OK but with success=false since we want to include
                // detailed information about why access was denied
                return Ok(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeAccessResponse>.ErrorResult(
                $"Error checking employee access: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }
}