using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using DataAccessLayer.RepositoryContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class RequestApprovalService : IRequestApprovalService
{
    private readonly ISheetsService _sheetsService;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IOrderService _orderService;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;

    public RequestApprovalService(
        ISheetsService sheetsService,
        ISubscriptionService subscriptionService,
        IOrderService orderService,
        IEmailService emailService,
        IUnitOfWork unitOfWork)
    {
        _sheetsService = sheetsService;
        _subscriptionService = subscriptionService;
        _orderService = orderService;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
    }

    public async Task<BaseResponse<string>> ApproveRequestAsync(int requestId)
    {
        try
        {
            string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
            string range = "'Enterprise'!A1:M1000";

            var requestDataResult = await _sheetsService.GetRequestByIdAsync(spreadsheetId, range, requestId);
            if (!requestDataResult.Success || requestDataResult.Data == null)
                return BaseResponse<string>.ErrorResult(requestDataResult.Message);

            var requestData = requestDataResult.Data;

            var company = await _unitOfWork
                .GetRepositoryByEntity<Company>()
                .GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c =>
                    c.CompanyName == requestData.CompanyName
                    && c.Organization.OrganizationName == requestData.OrganizationName);

            if (company == null)
                return BaseResponse<string>.ErrorResult(
                    $"Không tìm thấy công ty: {requestData.CompanyName} thuộc tổ chức: {requestData.OrganizationName}"
                );

            var subscriptionDto = await MapToSubscriptionDto(requestData);
            var subscriptionResult = await _subscriptionService.CreateEnterpriseSubscriptionAsync(subscriptionDto);
            if (!subscriptionResult.Success)
                return BaseResponse<string>.ErrorResult("Tạo gói dịch vụ thất bại.");

            var orderRequest = new OrderRequest
            {
                UserID = company.Organization.UserID,
                CompanyId = company.Id,
                SubscriptionIDs = new List<Guid> { (Guid)subscriptionResult.Data.Id }
            };

            var orderResult = await _orderService.CreateOrderAsync(orderRequest);
            if (!orderResult.Success)
                return BaseResponse<string>.ErrorResult($"Tạo đơn hàng thất bại: {orderResult.Message}");

            var rowIndexResult = await _sheetsService.GetRowIndexByRequestIdAsync(spreadsheetId, range, requestId);
            if (rowIndexResult.Success && rowIndexResult.Data.HasValue)
            {
                await _sheetsService.UpdateRequestStatusAsync(spreadsheetId, rowIndexResult.Data.Value, "Đã duyệt");
            }

            await _emailService.SendApprovalEmailAsync(
                requestData.Email,
                requestData.FullName,
                requestData.OrganizationName,
                requestData.CompanyName,
                orderResult.Data.Id);

            return BaseResponse<string>.SuccessResult($"Đã phê duyệt yêu cầu ID = {requestId} và gửi email xác nhận.");
        }
        catch (Exception ex)
        {
            return BaseResponse<string>.ErrorResult("Lỗi khi phê duyệt yêu cầu.", new List<string> { ex.Message });
        }
    }

    public async Task<BaseResponse<string>> RejectRequestAsync(int requestId, string reason = null)
    {
        try
        {
            string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
            string range = "'Enterprise'!A1:M1000";

            var requestDataResult = await _sheetsService.GetRequestByIdAsync(spreadsheetId, range, requestId);
            if (!requestDataResult.Success || requestDataResult.Data == null)
                return BaseResponse<string>.ErrorResult(requestDataResult.Message);

            var requestData = requestDataResult.Data;

            var rowIndexResult = await _sheetsService.GetRowIndexByRequestIdAsync(spreadsheetId, range, requestId);
            if (rowIndexResult.Success && rowIndexResult.Data.HasValue)
            {
                await _sheetsService.UpdateRequestStatusAsync(spreadsheetId, rowIndexResult.Data.Value, "Đã từ chối");
            }

            await _emailService.SendRejectEmailAsync(
                requestData.Email,
                requestData.FullName,
                requestData.OrganizationName,
                requestData.CompanyName,
                reason);

            return BaseResponse<string>.SuccessResult($"Đã từ chối yêu cầu ID = {requestId} và gửi email thông báo.");
        }
        catch (Exception ex)
        {
            return BaseResponse<string>.ErrorResult("Lỗi khi từ chối yêu cầu.", new List<string> { ex.Message });
        }
    }

    private async Task<SubscriptionCreateDto> MapToSubscriptionDto(SubscriptionRequestDto request)
    {
        var company = await _unitOfWork
            .GetRepository<ICompanyRepository>()
            .GetQueryable()
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c =>
                c.CompanyName == request.CompanyName
                && c.Organization.OrganizationName == request.OrganizationName
                && !c.IsDeleted);

        if (company == null)
            throw new Exception(
                $"Không tìm thấy công ty {request.CompanyName} thuộc tổ chức {request.OrganizationName}");

        // Tính toán BasePrice dựa trên FeaturePricing
        double basePrice = await CalculateBasePrice(request.DeviceCount, request.EmployeeCount, request.DurationMonths);

        return new SubscriptionCreateDto
        {
            CompanyName = request.CompanyName,
            OrganizationName = request.OrganizationName,
            SubscriptionName =
                $"Gói đăng ký doanh nghiệp của công ty {request.CompanyName} thuộc tổ chức {request.OrganizationName}",
            Description =
                $"Gói đăng ký dành cho doanh nghiệp {request.CompanyName}, được yêu cầu bởi {request.FullName}. Liên hệ: {request.Email}.",
            DeviceCount = request.DeviceCount,
            MaxEmployees = request.EmployeeCount,
            DurationMonths = request.DurationMonths >= 6 ? request.DurationMonths : 6,
            BasePrice = basePrice
        };
    }

    private async Task<double> CalculateBasePrice(int deviceCount, int employeeCount, int durationMonths)
    {
        try
        {
            // Đảm bảo durationMonths tối thiểu là 6 tháng
            durationMonths = durationMonths >= 6 ? durationMonths : 6;

            // Lấy thông tin giá từ bảng FeaturePricing
            var deviceFeature = await _unitOfWork
                .GetRepositoryByEntity<FeaturePricing>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Device && !fp.IsDeleted);

            var employeeFeature = await _unitOfWork
                .GetRepositoryByEntity<FeaturePricing>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Employee && !fp.IsDeleted);

            var cloudFeature = await _unitOfWork
                .GetRepositoryByEntity<FeaturePricing>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Cloud && !fp.IsDeleted);

            var mobileFeature = await _unitOfWork
                .GetRepositoryByEntity<FeaturePricing>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.MobileMaintenance && !fp.IsDeleted);

            if (deviceFeature == null || employeeFeature == null || cloudFeature == null)
            {
                return 0; // Hoặc có thể đặt một giá trị mặc định
            }

            // Tính phí thiết bị (không được giảm giá)
            double deviceFee = deviceCount * deviceFeature.Price;

            // Tính phí hàng tháng (nhân viên, cloud, mobile)
            double monthlyFee = durationMonths * (
                (employeeCount * employeeFeature.Price) +
                cloudFeature.Price +
                (mobileFeature?.Price ?? 0)
            );

            // Áp dụng giảm giá 10% cho gói từ 12 tháng trở lên
            double discount = 1.0;
            if (durationMonths >= 12)
            {
                discount = 0.9; // Giảm 10%
                monthlyFee *= discount;
            }

            // Tổng phí = phí thiết bị + phí hàng tháng
            double totalPrice = deviceFee + monthlyFee;

            // Làm tròn xuống đến triệu
            return totalPrice;
        }
        catch (Exception)
        {
            return 0;
        }
    }
}