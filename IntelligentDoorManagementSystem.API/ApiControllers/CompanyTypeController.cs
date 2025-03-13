using BusinessLogicLayer.Models.Requests.CompanyTypeRequest;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.Validators.CompanyType;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.CompanyType;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CompanyTypeController
        : BaseController<CompanyType, CompanyTypeResponse, CreateOrUpdateCompanyTypeRequest, ICompanyTypeService>
    {
        private readonly ICompanyTypeService _service;
        private readonly CreateOrUpdateCompanyTypeValidator _validator;

        public CompanyTypeController(
            ICompanyTypeService service,
            ILogger<
                BaseController<CompanyType, CompanyTypeResponse, CreateOrUpdateCompanyTypeRequest, ICompanyTypeService>
            > logger
        )
            : base(service, logger)
        {
            _service = service;
            _validator = new CreateOrUpdateCompanyTypeValidator();
        }

        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public override async Task<ActionResult<BaseResponse<CompanyTypeResponse>>> Create(
            [FromBody] CreateOrUpdateCompanyTypeRequest request
        )
        {
            try
            {
                var validationResult = await _validator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    return BadRequest(
                        BaseResponse<CompanyTypeResponse>.ErrorResult(
                            "Validation failed",
                            validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                        )
                    );
                }

                var response = await _service.CreateAsync(request);
                if (!response.Success)
                    return BadRequest(response);

                return CreatedAtAction(nameof(GetById), new { id = response.Data.Id }, response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating company type");
                return StatusCode(
                    500,
                    BaseResponse<CompanyTypeResponse>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "ADMIN")]
        public override async Task<ActionResult<BaseResponse<CompanyTypeResponse>>> Update(
            Guid id,
            [FromBody] CreateOrUpdateCompanyTypeRequest request
        )
        {
            try
            {
                var validationResult = await _validator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    return BadRequest(
                        BaseResponse<CompanyTypeResponse>.ErrorResult(
                            "Validation failed",
                            validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                        )
                    );
                }

                var response = await _service.UpdateAsync(id, request);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating company type with ID {Id}", id);
                return StatusCode(
                    500,
                    BaseResponse<CompanyTypeResponse>.ErrorResult("Internal server error")
                );
            }
        }
    }
}
