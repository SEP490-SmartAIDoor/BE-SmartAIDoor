using AutoMapper;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class OrganizationService : BaseService<Organization, CreateOrganizationRequest, OrganizationResponse>,
    IOrganizationService
{
    public OrganizationService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<OrganizationService> logger)
        : base(unitOfWork, mapper, logger)
    {
    }

    public override async Task<BaseResponse<OrganizationResponse>> CreateAsync(CreateOrganizationRequest request)
    {
        try
        {
            // Validate request
            if (string.IsNullOrEmpty(request.TaxCode))
                return BaseResponse<OrganizationResponse>.ErrorResult("Tax code is required");

            // Map request to entity
            var entity = _mapper.Map<Organization>(request);

            // Set default values
            entity.Status = OrganizationStatus.ACTIVE;
            entity.Code = GenerateOrgCode(); // Implement your code generation logic
            entity.CreatedDate = DateTime.UtcNow;
            entity.CreatedBy = request.UserID.ToString();

            // Save to database
            await _repository.AddAsync(entity);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
                return BaseResponse<OrganizationResponse>.ErrorResult("Failed to create organization");

            // Map to response
            var response = _mapper.Map<OrganizationResponse>(entity);
            return BaseResponse<OrganizationResponse>.SuccessResult(response, "Organization created successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating organization");
            return BaseResponse<OrganizationResponse>.ErrorResult("Error creating organization");
        }
    }

    private string GenerateOrgCode()
    {
        // Implement your organization code generation logic
        return $"ORG_{DateTime.Now.ToString("yyyyMMddHHmmss")}";
    }
}