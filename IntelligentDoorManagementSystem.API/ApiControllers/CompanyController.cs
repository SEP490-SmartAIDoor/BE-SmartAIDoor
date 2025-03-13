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
        : BaseController<Company, CompanyResponse, CreateOrUpdateCompanyRequest, ICompanyService>
    {
        private readonly ICompanyService _companyService;
        private readonly CreateOrUpdateCompanyValidator _validator;

        public CompanyController(
            ICompanyService companyService,
            ILogger<BaseController<Company, CompanyResponse, CreateOrUpdateCompanyRequest, ICompanyService>> logger
        )
            : base(companyService, logger)
        {
            _companyService = companyService;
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

                var response = await _companyService.CreateAsync(request);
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

                var response = await _companyService.UpdateAsync(id, request);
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
                var response = await _companyService.GetAllAsync(cancellationToken);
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
                var response = await _companyService.GetCompaniesByOrganizationIdAsync(organizationId);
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
                var response = await _companyService.DeleteAsync(id);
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
                var response = await _companyService.GetPagedListAsync(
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
                _logger.LogError(ex, "Error retrieving paged companies");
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
                var response = await _companyService.GetPagedListAsync(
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
                _logger.LogError(ex, "Error retrieving paged companies for organization {OrganizationId}", organizationId);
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
                var response = await _companyService.GetCompanyByOrganizationIdWithExpiryAsync(organizationId);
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
