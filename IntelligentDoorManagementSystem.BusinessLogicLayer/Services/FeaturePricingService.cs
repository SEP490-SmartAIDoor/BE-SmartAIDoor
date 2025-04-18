using AutoMapper;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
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

    public async Task<BaseResponse<FeaturePricingResponse>> UpdatePriceAsync(Guid id, double price)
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

            // Cập nhật giá
            featurePricing.Price = price;
            featurePricing.LastUpdatedDate = DateTime.UtcNow;

            // Cập nhật giá của các Subscription liên quan
            await UpdateRelatedSubscriptionsAsync(featurePricing);

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<FeaturePricingResponse>(featurePricing);

            return BaseResponse<FeaturePricingResponse>.SuccessResult(
                response,
                "Cập nhật giá và các gói đăng ký liên quan thành công!"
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

    private async Task UpdateRelatedSubscriptionsAsync(FeaturePricing featurePricing)
    {
        // Tìm tất cả SubscriptionFeature liên quan đến FeaturePricing
        var subscriptionFeatures = await _unitOfWork
            .GetRepositoryByEntity<SubscriptionFeature>()
            .GetQueryable()
            .Where(sf => sf.FeaturePricingId == featurePricing.Id && !sf.IsDeleted)
            .Include(sf => sf.Subscription)
            .ToListAsync();

        // Lấy danh sách các Subscription cần cập nhật
        var subscriptionsToUpdate = subscriptionFeatures
            .Select(sf => sf.Subscription)
            .Where(s => !s.IsDeleted)
            .Distinct()
            .ToList();

        // Cập nhật BasePrice cho từng Subscription
        foreach (var subscription in subscriptionsToUpdate)
        {
            // Tính toán lại BasePrice
            double newBasePrice = await CalculateBasePriceForSubscription(subscription);
            subscription.BasePrice = Math.Round(newBasePrice, 2);
            subscription.LastUpdatedDate = DateTime.UtcNow;

            _unitOfWork.GetRepositoryByEntity<Subscription>().Update(subscription);
        }
    }

    private async Task<double> CalculateBasePriceForSubscription(Subscription subscription)
    {
        // Lấy tất cả FeaturePricing liên quan đến Subscription
        var subscriptionFeatures = await _unitOfWork
            .GetRepositoryByEntity<SubscriptionFeature>()
            .GetQueryable()
            .Where(sf => sf.SubscriptionId == subscription.Id && !sf.IsDeleted)
            .Include(sf => sf.FeaturePricing)
            .ToListAsync();

        double basePrice = 0;

        // Tính giá dựa trên các FeaturePricing
        foreach (var subscriptionFeature in subscriptionFeatures)
        {
            var featurePricing = subscriptionFeature.FeaturePricing;
            switch (featurePricing.FeatureType)
            {
                case FeatureType.Employee:
                    basePrice += subscription.MaxEmployees * featurePricing.Price * subscription.DurationMonths;
                    break;
                case FeatureType.Device:
                    basePrice += subscription.DeviceCount * featurePricing.Price;
                    break;
                case FeatureType.Cloud:
                    basePrice += featurePricing.Price * subscription.DurationMonths;
                    break;
                case FeatureType.MobileMaintenance:
                    basePrice += featurePricing.Price * subscription.DurationMonths;
                    break;
            }
        }

        // Áp dụng chiết khấu 10% nếu DurationMonths = 12
        if (subscription.DurationMonths == 12)
        {
            double deviceFee = subscriptionFeatures
                .Where(sf => sf.FeaturePricing.FeatureType == FeatureType.Device)
                .Sum(sf => subscription.DeviceCount * sf.FeaturePricing.Price);

            double monthlyFee = basePrice - deviceFee;
            double discountedMonthlyFee = monthlyFee * 0.9; // Giảm 10%
            basePrice = deviceFee + discountedMonthlyFee;
        }

        // Làm tròn xuống đến triệu nếu cần
        return Math.Floor(basePrice / 1000000.0) * 1000000.0;
    }
}