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
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class PaymentService : BaseService<Payment, PaymentResponseModel, PaymentRequestModel>, IPaymentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<PaymentService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IBaseRepository<Payment> _repository;

    public PaymentService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<PaymentService> logger
    ) : base(unitOfWork, mapper, logger)
    {
        _repository = _unitOfWork.GetRepositoryByEntity<Payment>(); // 🔹 Lấy repository từ UnitOfWork
    }

    public async Task<BaseResponse<TransactionResponseModel>> HandlePaymentCallbackAsync(
        IQueryCollection queryParameters)
    {
        try
        {
            string orderId, orderInfo, resultCode;
            PaymentMethod paymentMethod;
            string paymentId = null, transactionId = null;

            Order order = null;
            Payment payment = null;
            double amount = 0; // ✅ Khởi tạo amount

            // ✅ Phát hiện MoMo hoặc VNPay Callback
            if (queryParameters.ContainsKey("partnerCode") && queryParameters["partnerCode"].ToString() == "MOMO")
            {
                // 🔹 MoMo Callback
                paymentMethod = PaymentMethod.MOMO;
                orderId = queryParameters["orderId"].ToString();
                orderInfo = queryParameters["orderInfo"].ToString();
                resultCode = queryParameters["resultCode"].ToString();

                // ✅ Lấy Amount từ callback
                amount = double.TryParse(queryParameters["amount"], out var parsedAmount) ? parsedAmount : 0;
                _logger.LogInformation($"[DEBUG] MoMo Amount Received: {amount}");

                // 🔹 Lấy trực tiếp Order từ orderId
                order = await _unitOfWork.GetRepositoryByEntity<Order>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id.ToString() == orderId);
            }
            else if (queryParameters.ContainsKey("vnp_TmnCode"))
            {
                // 🔹 VNPay Callback
                paymentMethod = PaymentMethod.VNPAY;
                var vnPayService = new VnPayLibrary();
                var vnPayResponse =
                    vnPayService.GetFullResponseData(queryParameters, _configuration["Vnpay:HashSecret"]);

                if (!vnPayResponse.Success)
                {
                    return BaseResponse<TransactionResponseModel>.ErrorResult("Giao dịch VNPay không hợp lệ.");
                }

                // ✅ Lấy mã Payment Code từ `vnp_TxnRef`
                string paymentCode = vnPayResponse.OrderId; // Đây chính là Payment.Code
                amount = vnPayResponse.Amount; // ✅ Lấy Amount từ VNPay
                orderInfo = vnPayResponse.OrderDescription;
                resultCode = vnPayResponse.VnPayResponseCode;
                paymentId = vnPayResponse.PaymentId;
                transactionId = vnPayResponse.TransactionId;

                _logger.LogInformation($"[DEBUG] VNPay Amount Received: {amount}");
                _logger.LogInformation($"[DEBUG] vnp_TxnRef received from VNPay: {vnPayResponse.OrderId}");

                var expectedPaymentCode = vnPayResponse.OrderId;
                _logger.LogInformation($"[DEBUG] Expected Payment Code: {expectedPaymentCode}");

                payment = await _unitOfWork.GetRepositoryByEntity<Payment>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(p => p.Code.Replace("-", "") == expectedPaymentCode);

                if (payment == null)
                {
                    _logger.LogWarning($"[WARNING] Payment not found for Code: {expectedPaymentCode}");
                    return BaseResponse<TransactionResponseModel>.ErrorResult("Không tìm thấy thanh toán.");
                }

                // ✅ Lấy Order từ Payment
                order = await _unitOfWork.GetRepositoryByEntity<Order>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == payment.OrderId);
            }
            else
            {
                return BaseResponse<TransactionResponseModel>.ErrorResult(
                    "Không xác định được phương thức thanh toán.");
            }

            // ✅ Kiểm tra lại Order & Payment trước khi xử lý tiếp
            if (order == null)
            {
                return BaseResponse<TransactionResponseModel>.ErrorResult("Không tìm thấy đơn hàng.");
            }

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
                case "0":
                case "00": // MoMo (0) and VNPay (00) Success Codes
                    transactionStatus = PaymentTransactionStatus.SUCCESSFUL;
                    paymentStatus = PaymentStatus.COMPLETED;
                    orderStatus = OrderStatus.COMPLETED;
                    message = "Giao dịch thành công! Đơn hàng của bạn đã được xử lý.";
                    break;
                case "1006":
                case "24": // MoMo (1006) & VNPay (24) - User Cancelled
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
            _unitOfWork.GetRepositoryByEntity<Payment>().Update(payment);
            _unitOfWork.GetRepositoryByEntity<Order>().Update(order);

            // ✅ Create a Transaction Record
            var transaction = new Transaction
            {
                Id = Guid.NewGuid(),
                Amount = amount, // ✅ Đảm bảo sử dụng Amount chính xác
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

            _logger.LogInformation($"[DEBUG] Final Transaction Amount: {transaction.Amount}");

            var response = _mapper.Map<TransactionResponseModel>(transaction);

            return BaseResponse<TransactionResponseModel>.SuccessResult(response, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in HandlePaymentCallbackAsync");
            return BaseResponse<TransactionResponseModel>.ErrorResult("Lỗi xử lý callback thanh toán.");
        }
    }

    public async Task<BaseResponse<List<PaymentResponseModel>>> GetPaymentsByUserIdAsync(Guid userId)
    {
        try
        {
            var payments = await _repository
                .GetQueryable()
                .Where(p => p.UserId == userId)
                .ToListAsync();

            var response = _mapper.Map<List<PaymentResponseModel>>(payments);

            return BaseResponse<List<PaymentResponseModel>>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPaymentsByUserIdAsync");
            return BaseResponse<List<PaymentResponseModel>>.ErrorResult("Lỗi khi lấy danh sách thanh toán.");
        }
    }

    /// <summary>
    /// Lấy danh sách thanh toán theo `OrderId`.
    /// </summary>
    public async Task<BaseResponse<List<PaymentResponseModel>>> GetPaymentsByOrderIdAsync(Guid orderId)
    {
        try
        {
            var payments = await _repository
                .GetQueryable()
                .Where(p => p.OrderId == orderId)
                .ToListAsync();

            var response = _mapper.Map<List<PaymentResponseModel>>(payments);

            return BaseResponse<List<PaymentResponseModel>>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPaymentsByOrderIdAsync");
            return BaseResponse<List<PaymentResponseModel>>.ErrorResult("Lỗi khi lấy danh sách thanh toán.");
        }
    }

    /// <summary>
    /// Lấy thông tin thanh toán theo `PaymentId`.
    /// </summary>
    public async Task<BaseResponse<PaymentResponseModel>> GetPaymentByIdAsync(Guid paymentId)
    {
        try
        {
            var payment = await _repository.GetById(paymentId);
            if (payment == null)
                return BaseResponse<PaymentResponseModel>.ErrorResult("Không tìm thấy thanh toán.");

            var response = _mapper.Map<PaymentResponseModel>(payment);
            return BaseResponse<PaymentResponseModel>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPaymentByIdAsync");
            return BaseResponse<PaymentResponseModel>.ErrorResult("Lỗi khi lấy thông tin thanh toán.");
        }
    }

    /// <summary>
    /// Lấy danh sách thanh toán có phân trang.
    /// </summary>
    public async Task<BaseListResponse<PaymentResponseModel>> GetPagedPaymentsAsync(
        int pageIndex,
        int pageSize,
        string searchTerm,
        string orderBy,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = _repository.GetQueryable();

            // Tìm kiếm theo mã thanh toán hoặc người dùng
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p =>
                    p.Code.Contains(searchTerm) ||
                    p.PersonName.Contains(searchTerm)
                );
            }

            // Sắp xếp theo orderBy
            query = orderBy switch
            {
                "amount" => query.OrderByDescending(p => p.Amount),
                "date" => query.OrderByDescending(p => p.CreatedDate),
                _ => query.OrderByDescending(p => p.CreatedDate)
            };

            // Lấy tổng số bản ghi
            var totalCount = await query.CountAsync(cancellationToken);

            // Phân trang
            var payments = await query
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var response = _mapper.Map<List<PaymentResponseModel>>(payments);

            return BaseListResponse<PaymentResponseModel>.SuccessResult(
                data: response,
                totalCount: totalCount,
                pageSize: pageSize,
                currentPage: pageIndex
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPagedPaymentsAsync");
            return BaseListResponse<PaymentResponseModel>.ErrorResult("Lỗi khi lấy danh sách thanh toán.");
        }
    }
}