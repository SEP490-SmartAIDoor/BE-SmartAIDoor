using BusinessLogicLayer.ServiceContracts;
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

    [HttpGet]
    public async Task<IActionResult> GetEmployees(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromQuery] Guid companyId = default)
    {
        var response = await _employeeService.GetEmployeesByCompanyIdAsync(pageNumber, pageSize, sortBy, sortDirection, searchTerm, companyId);
        return Ok(response);
    }
    
    [HttpGet("{id}")]
    public async Task<IActionResult> GetEmployeeDetail(Guid id)
    {
        try
        {
            var employeeDetail = await _employeeService.GetByIdAsync(id);
            return Ok(BaseResponse<EmployeeDetailResponse>.SuccessResult(employeeDetail, "User retrieved successfully."));
        }
        catch (Exception e)
        {
            return BadRequest(BaseResponse<EmployeeDetailResponse>.ErrorResult(e.Message, new List<string> { e.ToString() }));
        }
    }
}