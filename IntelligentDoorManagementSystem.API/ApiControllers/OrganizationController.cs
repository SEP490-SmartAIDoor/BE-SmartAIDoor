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
        : BaseController<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>
    {
        private readonly IOrganizationService _service;
        private readonly CreateOrUpdateOrganizationValidator _validator;

        public OrganizationController(
            IOrganizationService service,
            ILogger<
                BaseController<
                    Organization,
                    OrganizationResponse,
                    CreateOrUpdateOrganizationRequest
                >
            > logger
        )
            : base(service, logger)
        {
            _service = service;
            _validator = new CreateOrUpdateOrganizationValidator();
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

                var response = await _service.CreateAsync(request);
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

        [HttpPut]
        public override async Task<ActionResult<BaseResponse<OrganizationResponse>>> Update(
            Guid id,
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

                var response = await _service.UpdateAsync(id, request);
                if (!response.Success)
                    return response;

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating organization");
                return StatusCode(
                    500,
                    BaseResponse<OrganizationResponse>.ErrorResult("Internal server error")
                );
            }
        }
    }
}
