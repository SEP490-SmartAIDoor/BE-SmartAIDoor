using BusinessLogicLayer.Models.Requests.CompanyRequest;
using BusinessLogicLayer.Models.Requests.CompanyTypeRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.Validators.Company;
using BusinessLogicLayer.Validators.CompanyType;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.CompanyType;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CompanyController
        : BaseController<Company, CompanyResponse, CreateOrUpdateCompanyRequest>
    {
        private readonly ICompanyService _service;
        private readonly CreateOrUpdateCompanyValidator _validator;

        public CompanyController(
            ICompanyService service,
            ILogger<BaseController<Company, CompanyResponse, CreateOrUpdateCompanyRequest>> logger
        )
            : base(service, logger)
        {
            _service = service;
            _validator = new CreateOrUpdateCompanyValidator();
        }

        [HttpPost]
        [Authorize]
        public override async Task<ActionResult<BaseResponse<CompanyResponse>>> Create(
            [FromBody] CreateOrUpdateCompanyRequest request
        )
        {
            try
            {
                var validationResult = await _validator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    return BadRequest(
                        BaseResponse<CompanyResponse>.ErrorResult(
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
                _logger.LogError(ex, "Error creating company");
                return StatusCode(
                    500,
                    BaseResponse<CompanyResponse>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpPut("{id}")]
        [Authorize]
        public override async Task<ActionResult<BaseResponse<CompanyResponse>>> Update(
            Guid id,
            [FromBody] CreateOrUpdateCompanyRequest request
        )
        {
            try
            {
                var validationResult = await _validator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    return BadRequest(
                        BaseResponse<CompanyResponse>.ErrorResult(
                            "Validation failed",
                            validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                        )
                    );
                }

                var response = await _service.UpdateAsync(id, request);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating company");
                return StatusCode(
                    500,
                    BaseResponse<CompanyResponse>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpGet]
        [Authorize]
        public override async Task<ActionResult<BaseResponse<List<CompanyResponse>>>> GetAll(
            CancellationToken cancellationToken = default
        )
        {
            try
            {
                var response = await _service.GetAllAsync(cancellationToken);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving companies");
                return StatusCode(
                    500,
                    BaseResponse<List<CompanyResponse>>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpGet("{organization-id}/organization")]
        [Authorize]
        public async Task<ActionResult<BaseResponse<List<CompanyResponse>>>> GetByOrganizationId(
            [FromRoute(Name = "organization-id")] Guid organizationId
        )
        {
            try
            {
                var response = await _service.GetCompaniesByOrganizationIdAsync(organizationId);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving companies for organization {OrganizationId}",
                    organizationId
                );
                return StatusCode(
                    500,
                    BaseResponse<List<CompanyResponse>>.ErrorResult("Internal server error")
                );
            }
        }

        [HttpDelete("{id}")]
        [Authorize]
        public override async Task<ActionResult<BaseResponse<bool>>> Delete(Guid id)
        {
            try
            {
                var response = await _service.DeleteAsync(id);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting company");
                return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
            }
        }
    }
}
