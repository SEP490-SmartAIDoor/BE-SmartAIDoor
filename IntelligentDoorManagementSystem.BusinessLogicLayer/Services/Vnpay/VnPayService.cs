using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.ServiceContracts.Vnpay;
using IntelligentDoorManagementSystem.API.Libraries;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services.Vnpay;

public class VnPayService : IVnPayService
{
    private readonly IConfiguration _configuration;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<VnPayService> _logger;

    public VnPayService(IConfiguration configuration, IUnitOfWork unitOfWork, IHttpContextAccessor httpContextAccessor,
        ILogger<VnPayService> logger)
    {
        _configuration = configuration;
        _unitOfWork = unitOfWork;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

public async Task<string> CreatePaymentUrl(PaymentInformationModel model, HttpContext context)
{
    var timeZoneById = TimeZoneInfo.FindSystemTimeZoneById(_configuration["TimeZoneId"]);
    var timeNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZoneById);
    var pay = new VnPayLibrary();
    var urlCallBack = _configuration["Vnpay:PaymentBackReturnUrl"];

    var order = await _unitOfWork.GetRepositoryByEntity<Order>()
        .GetQueryable()
        .FirstOrDefaultAsync(o => o.Id.ToString() == model.OrderId);

    if (order == null)
    {
        throw new Exception("Order not found");
    }

    var currentUserId = UserHelper.GetCurrentUserId(context);
    var userPersonName = await GetUserPersonName(currentUserId);
    var paymentCode = await GeneratePaymentCode("PAY");

    var newPayment = new Payment
    {
        Id = Guid.NewGuid(),
        Code = paymentCode,
        Amount = order.TotalPrice,
        UserId = Guid.Parse(currentUserId),
        OrderId = order.Id,
        PersonName = userPersonName,
        Status = PaymentStatus.PENDING,
        Method = PaymentMethod.VNPAY,
        CreatedDate = DateTime.UtcNow
    };

    await _unitOfWork.GetRepositoryByEntity<Payment>().AddAsync(newPayment);
    await _unitOfWork.SaveChangesAsync();

    // ✅ Thêm dữ liệu vào request
    pay.AddRequestData("vnp_Version", _configuration["Vnpay:Version"]);
    pay.AddRequestData("vnp_Command", _configuration["Vnpay:Command"]);
    pay.AddRequestData("vnp_TmnCode", _configuration["Vnpay:TmnCode"]);
    var amount = (int)Math.Round(order.TotalPrice, 0) * 100; // Làm tròn số trước khi nhân
    _logger.LogInformation($"[DEBUG] Final vnp_Amount: {amount}");
    pay.AddRequestData("vnp_Amount", amount.ToString());
    pay.AddRequestData("vnp_CreateDate", timeNow.ToString("yyyyMMddHHmmss"));
    pay.AddRequestData("vnp_CurrCode", _configuration["Vnpay:CurrCode"]);
    pay.AddRequestData("vnp_IpAddr", pay.GetIpAddress(context));
    pay.AddRequestData("vnp_Locale", _configuration["Vnpay:Locale"]);
    pay.AddRequestData("vnp_OrderInfo", $"{userPersonName} Order: {order.Code}");
    pay.AddRequestData("vnp_ReturnUrl", urlCallBack);
    pay.AddRequestData("vnp_OrderType", "other");
    pay.AddRequestData("vnp_TxnRef", paymentCode.Replace("-", "")); // ✅ Đảm bảo chỉ chứa số

    // ✅ Tạo chữ ký từ chuỗi query đã sắp xếp
    var sortedQuery = pay.GetSortedQueryString(); 
    _logger.LogInformation($"[DEBUG] Raw Sorted Query String: {sortedQuery}");

    var secureHash = VnPayLibrary.HmacSha512(_configuration["Vnpay:HashSecret"], sortedQuery);
    _logger.LogInformation($"[DEBUG] Expected Secure Hash (Generated Before Sending): {secureHash}");

    // ✅ Thêm chữ ký vào request
    pay.AddRequestData("vnp_SecureHash", secureHash);

    // ✅ Tạo URL cuối cùng với chữ ký chính xác
    var paymentUrl = pay.CreateRequestUrl(_configuration["Vnpay:BaseUrl"]);

    _logger.LogInformation($"[DEBUG] Final Payment URL Sent to VNPAY: {paymentUrl}");

    return paymentUrl;
}



    public PaymentResponseModel PaymentExecute(IQueryCollection collections)
    {
        var pay = new VnPayLibrary();
        var response = pay.GetFullResponseData(collections, _configuration["Vnpay:HashSecret"]);

        return response;
    }


    private async Task<string> GetUserPersonName(string userId)
    {
        var user = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>()
            .GetQueryable()
            .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

        if (user == null)
        {
            throw new UnauthorizedAccessException("User not found.");
        }

        return user.PersonName;
    }

    protected virtual async Task<string> GeneratePaymentCode(string entityPrefix)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var transactionCount = await _unitOfWork.GetRepositoryByEntity<Payment>()
            .GetQueryable()
            .CountAsync(p => p.CreatedDate >= today && p.CreatedDate < tomorrow);
        var sequence = (transactionCount + 1).ToString("D4");
        return $"{entityPrefix}-{now:ddMMyyyy}-{sequence}";
    }
}