using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses;

namespace BusinessLogicLayer.ServiceContracts;

public interface IFeaturePricingService
{
    Task<BaseResponse<List<FeaturePricingResponse>>> GetAllAsync(int pageIndex, int pageSize, string searchTerm,
        FeatureType? featureType, CancellationToken cancellationToken = default);

    Task<BaseResponse<FeaturePricingResponse>> UpdatePriceAsync(Guid id, double price);
}