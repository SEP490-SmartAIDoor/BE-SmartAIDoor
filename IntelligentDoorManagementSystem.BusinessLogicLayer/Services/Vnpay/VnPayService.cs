using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Libraries;
using BusinessLogicLayer.ServiceContracts.Vnpay;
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
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<VnPayService> _logger;
    private readonly IUnitOfWork _unitOfWork;

    public VnPayService(IConfiguration configuration, IUnitOfWork unitOfWork, IHttpContextAccessor httpContextAccessor,
        ILogger<VnPayService> logger)
    {
        _configuration = configuration;
        _unitOfWork = unitOfWork;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task<string> CreatePaymentUrl(VnpayPaymentRequest model, HttpContext context)
    {
        var timeZoneById = TimeZoneInfo.FindSystemTimeZoneById(_configuration["TimeZoneId"]);
        var timeNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZoneById);
        var pay = new VnPayLibrary();
        var urlCallBack = _configuration["Vnpay:PaymentBackReturnUrl"];
        var order = await _unitOfWork.GetRepositoryByEntity<Order>()
            .GetQueryable()
            .FirstOrDefaultAsync(o => o.Id == model.OrderId);

        if (order == null)
            throw new Exception("Không tìm thấy đơn hàng.");

        var currentUserId = UserHelper.GetCurrentUserId(context);
        var userPersonName = await GetUserPersonName(currentUserId);

        Payment payment = await _unitOfWork.GetRepositoryByEntity<Payment>()
            .GetQueryable()
            .FirstOrDefaultAsync(p => p.OrderId == order.Id &&
                                      (p.Status == PaymentStatus.FAILED || p.Status == PaymentStatus.PENDING));

        if (payment != null)
        {
            if (payment.Status == PaymentStatus.FAILED)
            {
                payment.Status = PaymentStatus.PENDING;
                payment.LastUpdatedDate = DateTime.UtcNow;

                _unitOfWork.GetRepositoryByEntity<Payment>().Update(payment);
                await _unitOfWork.SaveChangesAsync();
            }
        }
        else
        {
            var paymentCode = await GeneratePaymentCode("PAY");
            payment = new Payment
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

            await _unitOfWork.GetRepositoryByEntity<Payment>().AddAsync(payment);
            await _unitOfWork.SaveChangesAsync();
        }

        // 🔢 Xử lý số tiền (VNPay yêu cầu nhân 100)
        var amount = (int)Math.Round(order.TotalPrice, 0) * 100;

        // 🔗 Gửi dữ liệu đến VNPay
        pay.AddRequestData("vnp_Version", _configuration["Vnpay:Version"]);
        pay.AddRequestData("vnp_Command", _configuration["Vnpay:Command"]);
        pay.AddRequestData("vnp_TmnCode", _configuration["Vnpay:TmnCode"]);
        pay.AddRequestData("vnp_Amount", amount.ToString());
        pay.AddRequestData("vnp_CreateDate", timeNow.ToString("yyyyMMddHHmmss"));
        pay.AddRequestData("vnp_CurrCode", _configuration["Vnpay:CurrCode"]);
        pay.AddRequestData("vnp_IpAddr", pay.GetIpAddress(context));
        pay.AddRequestData("vnp_Locale", _configuration["Vnpay:Locale"]);
        pay.AddRequestData("vnp_OrderInfo", $"{userPersonName} Order: {order.Code}");
        pay.AddRequestData("vnp_ReturnUrl", urlCallBack);
        pay.AddRequestData("vnp_OrderType", "other");
        pay.AddRequestData("vnp_TxnRef", payment.Code.Replace("-", ""));
        
        // 🔑 Ký hash để bảo mật
        var sortedQuery = pay.GetSortedQueryString();
        var hashSecret = _configuration["Vnpay:HashSecret"];
        var secureHash = VnPayLibrary.HmacSha512(hashSecret, sortedQuery);
        pay.AddRequestData("vnp_SecureHash", secureHash);

        // 🌍 Tạo URL thanh toán
        var paymentUrl = pay.CreateRequestUrl(_configuration["Vnpay:BaseUrl"]);
        _logger.LogInformation($"[DEBUG] Final Payment URL Sent to VNPAY: {paymentUrl}");

        return paymentUrl;
    }


    public PaymentResponse PaymentExecute(IQueryCollection collections)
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

        if (user == null) throw new UnauthorizedAccessException("User not found.");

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
        var sequence = (transactionCount + 1).ToString("D6");
        return $"{entityPrefix}-{now:ddMMyyyy}-{sequence}";
    }
}