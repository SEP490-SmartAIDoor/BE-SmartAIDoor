using System.Text.Json;
using AutoMapper;
using BusinessLogicLayer.Models.Momo;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.ServiceContracts;
using IntelligentDoorManagementSystem.API.Libraries;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class PaymentService : IPaymentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<PaymentService> _logger;
    private readonly IConfiguration _configuration;

    public PaymentService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<PaymentService> logger, IConfiguration configuration)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _configuration = configuration;
    }

public async Task<BaseResponse<TransactionResponseModel>> HandlePaymentCallbackAsync(IQueryCollection queryParameters)
{
    try
    {
        string orderId, amountString, orderInfo, resultCode;
        PaymentMethod paymentMethod;
        string paymentId = null, transactionId = null;

        // ✅ Detect whether it's MoMo or VNPay
        if (queryParameters.ContainsKey("partnerCode") && queryParameters["partnerCode"].ToString() == "MOMO")
        {
            // 🔹 MoMo Callback Handling
            paymentMethod = PaymentMethod.MOMO;
            orderId = queryParameters["orderId"].ToString();
            amountString = queryParameters["amount"].ToString();
            orderInfo = queryParameters["orderInfo"].ToString();
            resultCode = queryParameters["resultCode"].ToString();
        }
        else if (queryParameters.ContainsKey("vnp_TmnCode"))
        {
            // 🔹 VNPay Callback Handling
            paymentMethod = PaymentMethod.VNPAY;
            var vnPayService = new VnPayLibrary();
            var vnPayResponse = vnPayService.GetFullResponseData(queryParameters, _configuration["Vnpay:HashSecret"]);

            if (!vnPayResponse.Success)
            {
                return BaseResponse<TransactionResponseModel>.ErrorResult("Giao dịch VNPay không hợp lệ.");
            }

            orderId = vnPayResponse.OrderId;
            amountString = (double.Parse(vnPayResponse.VnPayResponseCode) / 100).ToString(); // Convert from cents
            orderInfo = vnPayResponse.OrderDescription;
            resultCode = vnPayResponse.VnPayResponseCode;
            paymentId = vnPayResponse.PaymentId;
            transactionId = vnPayResponse.TransactionId;
        }
        else
        {
            return BaseResponse<TransactionResponseModel>.ErrorResult("Không xác định được phương thức thanh toán.");
        }

        // ✅ Fetch Order and Payment Details
        var orderRepository = _unitOfWork.GetRepositoryByEntity<Order>();
        var order = await orderRepository.GetQueryable().FirstOrDefaultAsync(o => o.Id.ToString() == orderId);

        if (order == null)
        {
            return BaseResponse<TransactionResponseModel>.ErrorResult("Không tìm thấy đơn hàng.");
        }

        var paymentRepository = _unitOfWork.GetRepositoryByEntity<Payment>();
        var payment = await paymentRepository.GetQueryable()
            .FirstOrDefaultAsync(p => p.OrderId.ToString() == orderId);

        if (payment == null)
        {
            return BaseResponse<TransactionResponseModel>.ErrorResult("Không tìm thấy thanh toán.");
        }

        var userId = payment.UserId;
        var transactionStatus = PaymentTransactionStatus.FAILED;
        var paymentStatus = PaymentStatus.FAILED;
        var orderStatus = OrderStatus.CANCELLED;
        string message = "Giao dịch thất bại.";

        // ✅ Map Status Codes for Both MoMo and VNPay
        switch (resultCode)
        {
            case "0": case "00": // MoMo (0) and VNPay (00) Success Codes
                transactionStatus = PaymentTransactionStatus.SUCCESSFUL;
                paymentStatus = PaymentStatus.COMPLETED;
                orderStatus = OrderStatus.COMPLETED;
                message = "Giao dịch thành công! Đơn hàng của bạn đã được xử lý.";
                break;
            case "1006": case "24": // MoMo (1006) & VNPay (24) - User Cancelled
                transactionStatus = PaymentTransactionStatus.CANCELLED;
                paymentStatus = PaymentStatus.CANCELLED;
                orderStatus = OrderStatus.CANCELLED;
                message = "Giao dịch đã bị hủy bởi khách hàng.";
                break;
            case "1005":
                message = "Giao dịch thất bại do lỗi hệ thống hoặc kết nối mạng.";
                break;
            case "2001":
                message = "Khách hàng chưa hoàn tất thanh toán.";
                break;
            case "9000":
                message = "Giao dịch không thành công do lỗi không xác định.";
                break;
            default:
                message = $"Giao dịch thất bại với mã lỗi {resultCode}.";
                break;
        }

        // ✅ Update Payment and Order Status
        payment.Status = paymentStatus;
        order.OrderStatus = orderStatus;
        paymentRepository.Update(payment);
        orderRepository.Update(order);

        // ✅ Create a Transaction Record
        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            Amount = double.TryParse(amountString, out var amount) ? amount : 0,
            UserID = userId,
            PaymentId = payment.Id,
            OrderId = order.Id,
            OrderInfo = orderInfo,
            PaymentMethod = paymentMethod,
            TransactionId = transactionId,
            CreatedDate = DateTime.UtcNow,
            Status = transactionStatus
        };

        await _unitOfWork.GetRepositoryByEntity<Transaction>().AddAsync(transaction);
        await _unitOfWork.SaveChangesAsync();

        var response = _mapper.Map<TransactionResponseModel>(transaction);

        return BaseResponse<TransactionResponseModel>.SuccessResult(response, message);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error in HandlePaymentCallbackAsync");
        return BaseResponse<TransactionResponseModel>.ErrorResult("Lỗi xử lý callback thanh toán.");
    }
}

}