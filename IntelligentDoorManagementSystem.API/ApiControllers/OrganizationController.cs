using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.Validators.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OrganizationController
        : BaseController<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest, IOrganizationService>
    {
        private readonly IOrganizationService _organizationService;
        private readonly CreateOrUpdateOrganizationValidator _validator;

        public OrganizationController(
            IOrganizationService organizationService,
            ILogger<
                BaseController<
                    Organization,
                    OrganizationResponse,
                    CreateOrUpdateOrganizationRequest,
                    IOrganizationService
                >
            > logger
        )
            : base(organizationService, logger)
        {
            _organizationService = organizationService;
            _validator = new CreateOrUpdateOrganizationValidator();
        }

        [HttpGet]
        [Authorize]
        public override async Task<ActionResult<BaseResponse<List<OrganizationResponse>>>> GetAll(
            CancellationToken cancellationToken = default
        )
        {
            try
            {
                var response = await _organizationService.GetAllAsync(cancellationToken);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving organizations");
                return StatusCode(
                    500,
                    BaseResponse<List<OrganizationResponse>>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpGet("paged")]
        [Authorize]
        public override async Task<ActionResult<BaseListResponse<OrganizationResponse>>> GetPaged(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string searchTerm = "",
            [FromQuery] string orderBy = null,
            CancellationToken cancellationToken = default
        )
        {
            try
            {
                var response = await _organizationService.GetPagedListAsync(
                    pageIndex: pageIndex,
                    pageSize: pageSize,
                    orderBy: orderBy,
                    cancellationToken: cancellationToken
                );

                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving paged organizations");
                return StatusCode(
                    500,
                    BaseListResponse<OrganizationResponse>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpPost]
        public override async Task<ActionResult<BaseResponse<OrganizationResponse>>> Create(
            [FromBody] CreateOrUpdateOrganizationRequest request
        )
        {
            try
            {
                var validationResult = await _validator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    return BaseResponse<OrganizationResponse>.ErrorResult(
                        "Validation failed",
                        validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                    );
                }

                var response = await _organizationService.CreateAsync(request);
                if (!response.Success)
                    return response;

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating subscription");
                return StatusCode(
                    500,
                    BaseResponse<OrganizationResponse>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpPut("{id}")]
        [Authorize]
        public override async Task<ActionResult<BaseResponse<OrganizationResponse>>> Update(
            Guid id,
            [FromBody] CreateOrUpdateOrganizationRequest request
        )
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(
                        BaseResponse<OrganizationResponse>.ErrorResult(
                            "Invalid request",
                            ModelState
                                .Values.SelectMany(v => v.Errors)
                                .Select(e => e.ErrorMessage)
                                .ToList()
                        )
                    );
                }

                var response = await _organizationService.UpdateAsync(id, request);
                if (!response.Success)
                {
                    if (response.Message == "Organization not found")
                        return NotFound(response);
                    return BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating organization with ID {Id}", id);
                return StatusCode(
                    500,
                    BaseResponse<OrganizationResponse>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpDelete("{id}")]
        [Authorize]
        public override async Task<ActionResult<BaseResponse<bool>>> Delete(Guid id)
        {
            try
            {
                var response = await _organizationService.DeleteAsync(id);
                if (!response.Success)
                {
                    return response.Message == "Organization not found"
                        ? NotFound(response)
                        : BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting organization with ID {Id}", id);
                return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
            }
        }

        [HttpDelete("bulk")]
        [Authorize]
        public override async Task<ActionResult<BaseResponse<bool>>> DeleteRange(
            [FromBody] List<Guid> ids
        )
        {
            try
            {
                var response = await _organizationService.DeleteRangeAsync(ids);
                if (!response.Success)
                {
                    return response.Message == "No organizations found"
                        ? NotFound(response)
                        : BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk deleting organizations");
                return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
            }
        }
    }
}
