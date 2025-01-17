using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

// Controllers/OrganizationController.cs
[ApiController]
[Route("api/[controller]")]
public class OrganizationController : BaseController<Organization, CreateOrganizationRequest, OrganizationResponse>
{
    private readonly IOrganizationService _organizationService;

    public OrganizationController(
        IOrganizationService organizationService,
        ILogger<OrganizationController> logger)
        : base(organizationService, logger)
    {
        _organizationService = organizationService;
    }

    [HttpPost]
    public override async Task<ActionResult<BaseResponse<OrganizationResponse>>> Create(
        [FromBody] CreateOrganizationRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(BaseResponse<OrganizationResponse>.ErrorResult(
                    "Invalid request",
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                ));
            }

            var response = await _organizationService.CreateAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return CreatedAtAction(nameof(GetById), new { id = response.Data.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating organization");
            return StatusCode(500, BaseResponse<OrganizationResponse>.ErrorResult("Internal server error"));
        }
    }
}