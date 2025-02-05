using System.Text.Json;
using AutoMapper;
using BusinessLogicLayer.Models.Momo;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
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

    public PaymentService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<PaymentService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<BaseResponse<TransactionResponseModel>> HandlePaymentCallbackAsync(
        IQueryCollection queryParameters)
    {
        try
        {
            var resultCode = queryParameters["resultCode"].ToString();
            var orderId = queryParameters["orderId"].ToString();
            var amountString = queryParameters["amount"].ToString();
            var orderInfo = queryParameters["orderInfo"].ToString();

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

            if (resultCode == "0")
            {
                transactionStatus = PaymentTransactionStatus.SUCCESSFUL;
                paymentStatus = PaymentStatus.COMPLETED;
                orderStatus = OrderStatus.COMPLETED;
                message = "Giao dịch thành công! Đơn hàng của bạn đã được xử lý.";
            }
            else if (resultCode == "1006")
            {
                transactionStatus = PaymentTransactionStatus.CANCELLED;
                paymentStatus = PaymentStatus.CANCELLED;
                orderStatus = OrderStatus.CANCELLED;
                message = "Giao dịch đã bị hủy bởi khách hàng.";
            }
            else if (resultCode == "1005")
            {
                message = "Giao dịch thất bại do lỗi hệ thống hoặc kết nối mạng.";
            }
            else if (resultCode == "2001")
            {
                message = "⏳ Khách hàng chưa hoàn tất thanh toán.";
            }
            else if (resultCode == "9000")
            {
                message = "🛠 Giao dịch không thành công do lỗi không xác định.";
            }

            payment.Status = paymentStatus;
            order.OrderStatus = orderStatus;
            paymentRepository.Update(payment);
            orderRepository.Update(order);

            var transaction = new Transaction
            {
                Id = Guid.NewGuid(),
                Amount = double.TryParse(amountString, out var amount) ? amount : 0, // Ensure amount is valid
                UserID = userId,
                PaymentId = payment.Id,
                OrderId = order.Id,
                OrderInfo = orderInfo,
                Status = transactionStatus,
                CreatedDate = DateTime.UtcNow,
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