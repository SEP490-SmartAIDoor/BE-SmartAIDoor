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
    [Route("api/companies")]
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

        [HttpGet("paged")]
        [Authorize]
        public override async Task<ActionResult<BaseListResponse<CompanyResponse>>> GetPaged(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string searchTerm = "",
            [FromQuery] string orderBy = "",
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Validate page parameters
                if (pageIndex < 1 || pageSize < 1)
                {
                    return BadRequest(BaseListResponse<CompanyResponse>.ErrorResult("Invalid page index or page size"));
                }

                // Log the incoming request parameters for debugging
                _logger.LogInformation(
                    "Retrieving paged companies - PageIndex: {PageIndex}, PageSize: {PageSize}, SearchTerm: {SearchTerm}, OrderBy: {OrderBy}",
                    pageIndex, pageSize, searchTerm, orderBy);

                // Call the service with trimmed searchTerm
                var response = await _service.GetPagedListAsync(
                    searchTerm: searchTerm.Trim(),
                    orderBy: orderBy,
                    pageIndex: pageIndex,
                    pageSize: pageSize,
                    cancellationToken: cancellationToken
                );

                if (!response.Success)
                {
                    _logger.LogWarning("Service returned failure for paged companies request: {Message}",
                        response.Message);
                    return BadRequest(response);
                }

                // Verify the response data matches the requested page size (for debugging)
                if (response.Data?.Count > pageSize)
                {
                    _logger.LogWarning("Response data count ({Count}) exceeds requested page size ({PageSize})",
                        response.Data.Count, pageSize);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error retrieving paged companies with PageIndex: {PageIndex}, PageSize: {PageSize}, SearchTerm: {SearchTerm}, OrderBy: {OrderBy}",
                    pageIndex, pageSize, searchTerm, orderBy);
                return StatusCode(500, BaseListResponse<CompanyResponse>.ErrorResult("Internal server error"));
            }
        }

        [HttpGet("organization/{organization-id}/paged")]
        [Authorize]
        public async Task<ActionResult<BaseListResponse<CompanyResponse>>> GetPagedByOrganization(
            [FromRoute(Name = "organization-id")] Guid organizationId,
            [FromQuery(Name = "page-index")] int pageIndex = 1,
            [FromQuery(Name = "page-size")] int pageSize = 10,
            [FromQuery(Name = "search-term")] string searchTerm = "",
            [FromQuery(Name = "order-by")] string orderBy = "",
            CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _service.GetPagedListAsync(
                    filter: c => c.OrganizationID == organizationId,
                    searchTerm: searchTerm,
                    orderBy: orderBy,
                    pageIndex: pageIndex,
                    pageSize: pageSize,
                    cancellationToken: cancellationToken
                );

                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving paged companies for organization {OrganizationId}",
                    organizationId);
                return StatusCode(500, BaseListResponse<CompanyResponse>.ErrorResult("Internal server error"));
            }
        }

        [HttpGet("expiry")]
        [Authorize]
        public async Task<ActionResult<BaseResponse<List<CompanyExpiryResponse>>>> GetCompaniesWithExpiringOrders(
            [FromQuery] Guid organizationId)
        {
            try
            {
                var response = await _service.GetCompanyByOrganizationIdWithExpiryAsync(organizationId);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách công ty có Order sắp hết hạn hoặc chưa có Subscription.");
                return StatusCode(
                    500,
                    BaseResponse<List<CompanyExpiryResponse>>.ErrorResult("Lỗi máy chủ khi lấy danh sách công ty.")
                );
            }
        }
    }
}