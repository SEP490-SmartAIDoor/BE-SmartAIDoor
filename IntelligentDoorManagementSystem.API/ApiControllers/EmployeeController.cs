using BusinessLogicLayer.Models.Requests;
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
            return BadRequest(BaseListResponse<EmployeeResponse>.ErrorResult(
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
}