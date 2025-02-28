using System.Text.Json;
using AutoMapper;
using BusinessLogicLayer.Libraries;
using BusinessLogicLayer.Models.Momo;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.ServiceContracts.Momo;
using BusinessLogicLayer.ServiceContracts.Vnpay;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using PaymentRequest = BusinessLogicLayer.Models.Requests.PaymentRequest.PaymentRequest;

namespace BusinessLogicLayer.Services;

public class PaymentService : BaseService<Payment, PaymentResponse, PaymentRequest>, IPaymentService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<PaymentService> _logger;
    private readonly IMapper _mapper;
    private readonly IBaseRepository<Payment> _paymentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMomoService _momoService;
    private readonly IVnPayService _vnPayService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PaymentService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<PaymentService> logger,
        IConfiguration configuration,
        IDistributedCache cache,
        IHttpContextAccessor httpContextAccessor,
        IMomoService momoService,
        IVnPayService vnPayService
    ) : base(unitOfWork, mapper, logger, cache)

    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _configuration = configuration;
        _httpContextAccessor = httpContextAccessor;
        _momoService = momoService;
        _vnPayService = vnPayService;
    }

    public async Task<BaseResponse<TransactionResponse>> HandlePaymentCallbackAsync(IQueryCollection queryParameters)
    {
        try
        {
            string resultCode, orderId = null, orderInfo = null, paymentId = null, transactionId = null;
            PaymentMethod paymentMethod;
            double amount = 0;

            Order order = null;
            Payment payment = null;
            Company company = null;
            Organization organization = null;

            if (queryParameters.ContainsKey("partnerCode") && queryParameters["partnerCode"].ToString() == "MOMO")
            {
                paymentMethod = PaymentMethod.MOMO;
                orderId = queryParameters["orderId"].ToString();
                orderInfo = queryParameters["orderInfo"].ToString();
                resultCode = queryParameters["resultCode"].ToString();
                amount = double.TryParse(queryParameters["amount"], out var parsedAmount) ? parsedAmount : 0;

                order = await _unitOfWork.GetRepositoryByEntity<Order>()
                    .GetQueryable()
                    .Include(o => o.Company)
                    .ThenInclude(c => c.Organization)
                    .FirstOrDefaultAsync(o => o.Id.ToString() == orderId);

                if (order != null)
                {
                    payment = await _unitOfWork.GetRepositoryByEntity<Payment>()
                        .GetQueryable()
                        .FirstOrDefaultAsync(p => p.OrderId == order.Id);

                    company = order.Company;
                    organization = company?.Organization;
                }
            }
            else if (queryParameters.ContainsKey("vnp_TmnCode"))
            {
                paymentMethod = PaymentMethod.VNPAY;
                var vnPay = new VnPayLibrary();
                var vnPayResponse =
                    vnPay.GetFullResponseData(queryParameters, _configuration["Vnpay:HashSecret"]);

                if (!vnPayResponse.Success)
                    return BaseResponse<TransactionResponse>.ErrorResult("Giao dịch VNPay không hợp lệ.");

                var paymentCode = vnPayResponse.OrderId;
                amount = vnPayResponse.Amount;
                orderInfo = vnPayResponse.OrderDescription;
                resultCode = vnPayResponse.VnPayResponseCode;
                paymentId = vnPayResponse.PaymentId;
                transactionId = vnPayResponse.TransactionId;

                payment = await _unitOfWork.GetRepositoryByEntity<Payment>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(p => p.Code.Replace("-", "") == paymentCode);

                if (payment != null)
                {
                    order = await _unitOfWork.GetRepositoryByEntity<Order>()
                        .GetQueryable()
                        .Include(o => o.Company)
                        .ThenInclude(c => c.Organization)
                        .FirstOrDefaultAsync(o => o.Id == payment.OrderId);

                    company = order?.Company;
                    organization = company?.Organization;
                }
            }
            else
            {
                return BaseResponse<TransactionResponse>.ErrorResult("Không xác định được phương thức thanh toán.");
            }

            if (order == null || payment == null)
            {
                return BaseResponse<TransactionResponse>.ErrorResult("Không tìm thấy đơn hàng hoặc thanh toán.");
            }

            var transactionStatus = PaymentTransactionStatus.FAILED;
            var paymentStatus = PaymentStatus.FAILED;
            var orderStatus = OrderStatus.CANCELLED;
            var message = "Giao dịch thất bại.";

            if (resultCode == "0" || resultCode == "00")
            {
                transactionStatus = PaymentTransactionStatus.SUCCESSFUL;
                paymentStatus = PaymentStatus.COMPLETED;
                orderStatus = OrderStatus.COMPLETED;
                message = "Giao dịch thành công!";
            }
            // Tạo hóa đơn nếu chưa có
            var invoiceRepo = _unitOfWork.GetRepositoryByEntity<Invoice>();
            var existingInvoice = await invoiceRepo.GetQueryable()
                .FirstOrDefaultAsync(i => i.OrderID == order.Id);
            if(existingInvoice == null)
            {
                // Giả sử bạn có hàm GenerateInvoiceCode() để tạo mã hóa đơn
                var invoice = new Invoice
                {
                    Id = Guid.NewGuid(),
                    OrderID = order.Id,
                    InvoiceCode = GenerateInvoiceCode(), // Bạn cần tự triển khai hàm này
                    InvoiceDate = DateTime.Now,
                    PaymentMethod = paymentMethod.ToString(),
                    PaymentStatus = paymentStatus,
                    OrderStatus = orderStatus,
                    OrderCode = order.Code,
                    TotalPrice = order.TotalPrice,
                    TotalMaxEmployees = order.TotalMaxEmployees, // Giả sử Order có trường này
                    TotalDevices = order.TotalDevices,           // Giả sử Order có trường này
                    Description = $"Hóa đơn cho đơn hàng {order.Id}",
                    Order = order
                };

                await invoiceRepo.AddAsync(invoice);
            }

            payment.Status = paymentStatus;
            order.OrderStatus = orderStatus;
            _unitOfWork.GetRepositoryByEntity<Payment>().Update(payment);
            _unitOfWork.GetRepositoryByEntity<Order>().Update(order);

            var transaction = await _unitOfWork.GetRepositoryByEntity<Transaction>()
                .GetQueryable()
                .FirstOrDefaultAsync(t => t.OrderId == order.Id && t.PaymentId == payment.Id);

            if (transaction != null)
            {
                transaction.Status = transactionStatus;
                transaction.TransactionId = transactionId;
                transaction.LastUpdatedDate = DateTime.UtcNow;
                _unitOfWork.GetRepositoryByEntity<Transaction>().Update(transaction);
            }
            else
            {
                transaction = new Transaction
                {
                    Id = Guid.NewGuid(),
                    Amount = amount,
                    UserID = payment.UserId,
                    PaymentId = payment.Id,
                    OrderId = order.Id,
                    OrderInfo = orderInfo,
                    PaymentMethod = paymentMethod,
                    TransactionId = transactionId,
                    CreatedDate = DateTime.UtcNow,
                    Status = transactionStatus
                };

                await _unitOfWork.GetRepositoryByEntity<Transaction>().AddAsync(transaction);
            }

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<TransactionResponse>(transaction);
            response.CompanyId = company?.Id;
            response.CompanyName = company?.CompanyName;
            response.OrganizationId = organization?.Id;
            response.OrganizationName = organization?.OrganizationName;

            return BaseResponse<TransactionResponse>.SuccessResult(response, message);
        }
        catch (Exception ex)
        {
            return BaseResponse<TransactionResponse>.ErrorResult("Lỗi xử lý callback thanh toán.");
        }
    }

    public async Task<BaseResponse<string>> RetryPaymentAsync(Guid orderId, PaymentMethod paymentMethod)
    {
        try
        {
            var existingPayment = await _unitOfWork.GetRepositoryByEntity<Payment>()
                .GetQueryable()
                .FirstOrDefaultAsync(p => p.OrderId == orderId && p.Status == PaymentStatus.FAILED);

            if (existingPayment == null)
            {
                return BaseResponse<string>.ErrorResult("Không tìm thấy thanh toán thất bại để thanh toán lại.");
            }

            var order = await _unitOfWork.GetRepositoryByEntity<Order>()
                .GetQueryable()
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return BaseResponse<string>.ErrorResult("Không tìm thấy đơn hàng.");

            var userPersonName = await GetUserPersonName(existingPayment.UserId.ToString());

            existingPayment.Status = PaymentStatus.PENDING;
            existingPayment.LastUpdatedDate = DateTime.UtcNow;

            _unitOfWork.GetRepositoryByEntity<Payment>().Update(existingPayment);
            await _unitOfWork.SaveChangesAsync();

            string paymentUrl;
            if (paymentMethod == PaymentMethod.VNPAY)
            {
                paymentUrl = await _vnPayService.CreatePaymentUrl(new VnpayPaymentRequest { OrderId = order.Id },
                    _httpContextAccessor.HttpContext);
            }
            else if (paymentMethod == PaymentMethod.MOMO)
            {
                paymentUrl = await _momoService.CreatePaymentAsync(new MomoPaymentRequest { OrderId = order.Id });
            }
            else
            {
                return BaseResponse<string>.ErrorResult("Phương thức thanh toán không hợp lệ.");
            }

            return BaseResponse<string>.SuccessResult(paymentUrl, "Vui lòng thanh toán lại!");
        }
        catch (Exception ex)
        {
            return BaseResponse<string>.ErrorResult("Lỗi khi xử lý thanh toán lại.");
        }
    }


    public async Task<BaseResponse<List<PaymentResponse>>> GetPaymentsByUserIdAsync(Guid userId)
    {
        try
        {
            var payments = await _repository
                .GetQueryable()
                .Where(p => p.UserId == userId)
                .ToListAsync();

            var response = _mapper.Map<List<PaymentResponse>>(payments);

            return BaseResponse<List<PaymentResponse>>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            return BaseResponse<List<PaymentResponse>>.ErrorResult("Lỗi khi lấy danh sách thanh toán.");
        }
    }

    public async Task<BaseResponse<List<PaymentResponse>>> GetPaymentsByOrderIdAsync(Guid orderId)
    {
        try
        {
            var payments = await _repository
                .GetQueryable()
                .Where(p => p.OrderId == orderId)
                .ToListAsync();

            var response = _mapper.Map<List<PaymentResponse>>(payments);

            return BaseResponse<List<PaymentResponse>>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            return BaseResponse<List<PaymentResponse>>.ErrorResult("Lỗi khi lấy danh sách thanh toán.");
        }
    }

    public async Task<BaseResponse<PaymentResponse>> GetPaymentByIdAsync(Guid paymentId)
    {
        try
        {
            var payment = await _repository.GetById(paymentId);
            if (payment == null)
                return BaseResponse<PaymentResponse>.ErrorResult("Không tìm thấy thanh toán.");

            var response = _mapper.Map<PaymentResponse>(payment);
            return BaseResponse<PaymentResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            return BaseResponse<PaymentResponse>.ErrorResult("Lỗi khi lấy thông tin thanh toán.");
        }
    }

    public async Task<BaseListResponse<PaymentResponse>> GetPagedPaymentsAsync(
        int pageIndex,
        int pageSize,
        string searchTerm,
        string orderBy,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = _repository.GetQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
                query = query.Where(p =>
                    p.Code.Contains(searchTerm) ||
                    p.PersonName.Contains(searchTerm)
                );

            query = orderBy switch
            {
                "amount" => query.OrderByDescending(p => p.Amount),
                "date" => query.OrderByDescending(p => p.CreatedDate),
                _ => query.OrderByDescending(p => p.CreatedDate)
            };

            var totalCount = await query.CountAsync(cancellationToken);

            var payments = await query
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var response = _mapper.Map<List<PaymentResponse>>(payments);

            return BaseListResponse<PaymentResponse>.SuccessResult(
                response,
                totalCount,
                pageSize,
                pageIndex
            );
        }
        catch (Exception ex)
        {
            return BaseListResponse<PaymentResponse>.ErrorResult("Lỗi khi lấy danh sách thanh toán.");
        }
    }

    private async Task<string> GetUserPersonName(string userId)
    {
        var user = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>()
            .GetQueryable()
            .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

        if (user == null) throw new UnauthorizedAccessException("User not found.");

        return user.PersonName;
    }

    protected virtual string GeneratePaymentCode(string entityPrefix, int length = 6)
    {
        var now = DateTime.UtcNow;
        var sequence = Guid.NewGuid().ToString().Substring(0, length);
        return $"{entityPrefix}-{now:ddMMyyyy}-{sequence}";
    }
    protected virtual string GenerateInvoiceCode()
    {
        var now = DateTime.UtcNow;
        var datePart = now.ToString("yyyyMMdd");
        var uniquePart = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
        return $"INV-{datePart}-{uniquePart}";
    }

}