using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.RepositoryContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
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

    public async Task ApproveRequestAsync(int requestId)
    {
        string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
        string range = "'Sheet1'!A1:M1000";

        // 1. Lấy dữ liệu từ sheet
        var requestData = await _sheetsService.GetRequestByIdAsync(spreadsheetId, range, requestId);
        if (requestData == null)
            throw new Exception($"Không tìm thấy request với ID = {requestId}");

        // 2. Tìm Company dựa theo CompanyName và OrganizationName
        var company = await _unitOfWork
            .GetRepositoryByEntity<Company>()
            .GetQueryable()
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c => 
                c.CompanyName == requestData.CompanyName 
                && c.Organization.OrganizationName == requestData.OrganizationName);

        if (company == null)
            throw new Exception($"Không tìm thấy Company: {requestData.CompanyName} thuộc tổ chức: {requestData.OrganizationName}");

        // 3. Tạo Subscription (Enterprise)
        var subscriptionDto = await MapToSubscriptionDto(requestData);
        var subscriptionResult = await _subscriptionService.CreateEnterpriseSubscriptionAsync(subscriptionDto);
        if (!subscriptionResult.Success)
            throw new Exception("Tạo subscription thất bại.");

        // 4. Tạo Order
        var orderRequest = new OrderRequest
        {
            CompanyId = company.Id,
            SubscriptionIDs = new List<Guid> { (Guid)subscriptionResult.Data.Id }
        };

        var orderResult = await _orderService.CreateAsync(orderRequest);
        if (!orderResult.Success)
            throw new Exception($"Tạo đơn hàng thất bại: {orderResult.Message}");

        var orderId = orderResult.Data.Id;

        // 5. Cập nhật trạng thái "Đã duyệt"
        var rowIndex = await _sheetsService.GetRowIndexByRequestIdAsync(spreadsheetId, range, requestId);
        if (rowIndex.HasValue)
        {
            await _sheetsService.UpdateRequestStatusAsync(spreadsheetId, rowIndex.Value, "Đã duyệt");
        }

        // 6. Gửi Email phê duyệt
        await _emailService.SendApprovalEmailAsync(
            requestData.Email,
            requestData.FullName,
            requestData.OrganizationName,
            requestData.CompanyName,
            orderId);
    }

    public async Task RejectRequestAsync(int requestId, string reason = null)
    {
        string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
        string range = "'Sheet1'!A1:M1000";

        var requestData = await _sheetsService.GetRequestByIdAsync(spreadsheetId, range, requestId);
        if (requestData == null)
            throw new Exception($"Không tìm thấy request với ID = {requestId}");

        // 1. Cập nhật trạng thái "Đã từ chối"
        var rowIndex = await _sheetsService.GetRowIndexByRequestIdAsync(spreadsheetId, range, requestId);
        if (rowIndex.HasValue)
        {
            await _sheetsService.UpdateRequestStatusAsync(spreadsheetId, rowIndex.Value, "Đã từ chối");
        }

        // 2. Gửi Email từ chối
        await _emailService.SendRejectEmailAsync(
            requestData.Email,
            requestData.FullName,
            requestData.OrganizationName,
            requestData.CompanyName,
            reason);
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
            throw new Exception($"Không tìm thấy công ty {request.CompanyName} thuộc tổ chức {request.OrganizationName}");

        return new SubscriptionCreateDto
        {
            CompanyName = request.CompanyName,
            OrganizationName = request.OrganizationName,
            SubscriptionName =
                $"Gói đăng ký doanh nghiệp của công ty {request.CompanyName} thuộc tổ chức {request.OrganizationName}",
            Description =
                $"Gói đăng ký dành cho doanh nghiệp {request.CompanyName}, được yêu cầu bởi {request.FullName}. Liên hệ: {request.Email}.", // Mình nghĩ câu này hợp lý
            DeviceCount = request.DeviceCount,
            MaxEmployees = request.EmployeeCount,
            DurationMonths = request.DurationMonths >= 6 ? request.DurationMonths : 6,
            BasePrice = 1000000
        };
    }
}