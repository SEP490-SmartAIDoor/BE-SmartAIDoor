using AutoMapper;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class FeaturePricingService : IFeaturePricingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public FeaturePricingService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<BaseResponse<List<FeaturePricingResponse>>> GetAllAsync(
        int pageIndex,
        int pageSize,
        string searchTerm,
        FeatureType? featureType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _unitOfWork
                .GetRepositoryByEntity<FeaturePricing>()
                .GetQueryable()
                .Where(fp => !fp.IsDeleted);

            // Lọc theo tên feature nếu có searchTerm
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(fp => fp.FeatureName.Contains(searchTerm));
            }

            // Lọc theo FeatureType nếu có
            if (featureType.HasValue)
            {
                query = query.Where(fp => fp.FeatureType == featureType.Value);
            }

            var featurePricings = await query
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            if (!featurePricings.Any())
            {
                return BaseResponse<List<FeaturePricingResponse>>.ErrorResult(
                    "Không tìm thấy dữ liệu."
                );
            }

            var totalRecords = await query.CountAsync(cancellationToken);

            var responses = _mapper.Map<List<FeaturePricingResponse>>(featurePricings);

            return BaseResponse<List<FeaturePricingResponse>>.SuccessResult(
                responses,
                "Lấy danh sách FeaturePricing thành công."
            );
        }
        catch (Exception ex)
        {
            return BaseResponse<List<FeaturePricingResponse>>.ErrorResult(
                "Lỗi khi lấy danh sách FeaturePricing.",
                new List<string> { ex.Message }
            );
        }
    }

    public async Task<BaseResponse<FeaturePricingResponse>> UpdatePriceAsync(
        Guid id,
        double price)
    {
        try
        {
            var featurePricing = await _unitOfWork
                .GetRepositoryByEntity<FeaturePricing>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.Id == id && !fp.IsDeleted);

            if (featurePricing == null)
            {
                return BaseResponse<FeaturePricingResponse>.ErrorResult(
                    $"Không tìm thấy FeaturePricing với ID {id}."
                );
            }

            // Chỉ cập nhật giá
            featurePricing.Price = price;
            featurePricing.LastUpdatedDate = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<FeaturePricingResponse>(featurePricing);

            return BaseResponse<FeaturePricingResponse>.SuccessResult(
                response,
                "Cập nhật giá thành công!"
            );
        }
        catch (Exception ex)
        {
            return BaseResponse<FeaturePricingResponse>.ErrorResult(
                "Lỗi khi cập nhật giá.",
                new List<string> { ex.Message }
            );
        }
    }
}