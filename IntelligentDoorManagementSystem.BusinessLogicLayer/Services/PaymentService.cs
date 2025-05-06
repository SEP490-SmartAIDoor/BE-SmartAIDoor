using AutoMapper;
using BusinessLogicLayer.Libraries;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.ServiceContracts.Momo;
using BusinessLogicLayer.ServiceContracts.Vnpay;
using DataAccessLayer.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using PaymentRequest = BusinessLogicLayer.Models.Requests.PaymentRequest.PaymentRequest;
using PaymentResponse = SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay.PaymentResponse;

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
        _paymentRepository = _unitOfWork.GetRepositoryByEntity<Payment>();
    }

    public async Task<BaseResponse<PaymentCallBackResponse>> HandlePaymentCallbackAsync(
        IQueryCollection queryParameters)
    {
        try
        {
            string resultCode, orderId = null, orderInfo = null, paymentId = null;
            PaymentMethod paymentMethod;
            double amount = 0;

            Order order = null;
            Payment payment = null;
            Company company = null;
            Organization organization = null;

            // Xử lý cho MOMO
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
            // Xử lý cho VNPAY
            else if (queryParameters.ContainsKey("vnp_TmnCode"))
            {
                paymentMethod = PaymentMethod.VNPAY;
                var vnPay = new VnPayLibrary();

                PaymentResponse vnPayResponse;
                try
                {
                    vnPayResponse = vnPay.GetFullResponseData(queryParameters, _configuration["Vnpay:HashSecret"]);
                }
                catch (Exception)
                {
                    return BaseResponse<PaymentCallBackResponse>.ErrorResult("Lỗi khi parse dữ liệu VNPAY.");
                }

                if (!vnPayResponse.Success)
                    return BaseResponse<PaymentCallBackResponse>.ErrorResult("Giao dịch VNPay không hợp lệ.");

                var paymentCode = vnPayResponse.OrderId;
                amount = vnPayResponse.Amount;
                orderInfo = vnPayResponse.OrderDescription;
                resultCode = vnPayResponse.VnPayResponseCode;
                paymentId = vnPayResponse.PaymentId;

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
                return BaseResponse<PaymentCallBackResponse>.ErrorResult("Không xác định được phương thức thanh toán.");
            }

            if (order == null || payment == null)
                return BaseResponse<PaymentCallBackResponse>.ErrorResult("Không tìm thấy đơn hàng hoặc thanh toán.");

            var paymentStatus = PaymentStatus.FAILED;
            var orderStatus = OrderStatus.CANCELLED;
            var message = "Giao dịch thất bại.";

            if (resultCode == "0" || resultCode == "00")
            {
                paymentStatus = PaymentStatus.COMPLETED;
                orderStatus = OrderStatus.COMPLETED;
                message = "Giao dịch thành công!";

                // Tạo thông báo cho ADMIN và MANAGER
                await CreateNotificationsForPaymentSuccess(order, company, organization);
            }

            var invoiceRepo = _unitOfWork.GetRepositoryByEntity<Invoice>();
            var existingInvoice = await invoiceRepo.GetQueryable()
                .FirstOrDefaultAsync(i => i.OrderID == order.Id);

            if (existingInvoice == null)
            {
                var invoice = new Invoice
                {
                    Id = Guid.NewGuid(),
                    OrderID = order.Id,
                    PaymentID = payment.Id,
                    InvoiceCode = GenerateInvoiceCode(),
                    InvoiceDate = DateTime.Now,
                    Description = $"Hóa đơn cho đơn hàng {order.Code}",
                    Order = order,
                    Payment = payment
                };
                await invoiceRepo.AddAsync(invoice);
            }

            payment.Status = paymentStatus;
            payment.OrderInfo = orderInfo ?? string.Empty;
            _paymentRepository.Update(payment);

            order.OrderStatus = orderStatus;
            _unitOfWork.GetRepositoryByEntity<Order>().Update(order);

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<PaymentCallBackResponse>(payment);
            response.CompanyId = company?.Id;
            response.CompanyName = company?.CompanyName;
            response.OrganizationId = organization?.Id;
            response.OrganizationName = organization?.OrganizationName;

            return BaseResponse<PaymentCallBackResponse>.SuccessResult(response, message);
        }
        catch (Exception)
        {
            return BaseResponse<PaymentCallBackResponse>.ErrorResult("Lỗi xử lý callback thanh toán.");
        }
    }

    private async Task CreateNotificationsForPaymentSuccess(Order order, Company company, Organization organization)
    {
        var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();
        var userRepo = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var roleRepo = _unitOfWork.GetRepositoryByEntity<Role>();

        // Lấy danh sách người dùng có vai trò ADMIN và MANAGER
        var adminRole = await roleRepo.GetQueryable()
            .FirstOrDefaultAsync(r => r.RoleName == "ADMIN");
        var managerRole = await roleRepo.GetQueryable()
            .FirstOrDefaultAsync(r => r.RoleName == "MANAGER");

        var adminUsers = adminRole != null
            ? await userRepo.GetQueryable()
                .Where(u => u.UserRoles.Any(ur => ur.RoleID == adminRole.Id))
                .ToListAsync()
            : new List<ApplicationUser>();

        var managerUsers = managerRole != null
            ? await userRepo.GetQueryable()
                .Where(u => u.UserRoles.Any(ur => ur.RoleID == managerRole.Id))
                .ToListAsync()
            : new List<ApplicationUser>();

        var notifications = new List<Notification>();

        // Tạo thông báo cho ADMIN
        foreach (var admin in adminUsers)
        {
            notifications.Add(new Notification
            {
                UserId = admin.Id,
                NotificationType =
                    NotificationType.SubscriptionExpiringSoon,
                Title = "Phân bổ thiết bị cho đơn hàng mới",
                Message =
                    $"Công ty {company?.CompanyName} thuộc tổ chức {organization?.OrganizationName} vừa hoàn tất thanh toán gói dịch vụ mới. Vui lòng phân bổ thiết bị.",
                CreatedDate = DateTime.Now,
                IsRead = false,
                EndDate = DateTime.Now.AddDays(7)
            });
        }

        // Tạo thông báo cho MANAGER
        foreach (var manager in managerUsers)
        {
            notifications.Add(new Notification
            {
                UserId = manager.Id,
                NotificationType =
                    NotificationType.SubscriptionExpiringSoon,
                Title = "Đơn hàng mới được xác nhận",
                Message =
                    $"Đơn hàng {order.Code} từ công ty {company?.CompanyName} đã thanh toán thành công. Vui lòng kiểm tra chi tiết.",
                CreatedDate = DateTime.Now,
                IsRead = false,
                EndDate = DateTime.Now.AddDays(7)
            });
        }

        // Lưu tất cả thông báo
        await notificationRepo.AddRangeAsync(notifications);
        await _unitOfWork.SaveChangesAsync();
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
            existingPayment.LastUpdatedDate = DateTime.Now;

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
        var now = DateTime.Now;
        var sequence = Guid.NewGuid().ToString().Substring(0, length);
        return $"{entityPrefix}-{now:ddMMyyyy}-{sequence}";
    }

    protected virtual string GenerateInvoiceCode()
    {
        var now = DateTime.Now;
        var datePart = now.ToString("yyyyMMdd");
        var uniquePart = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
        return $"INV-{datePart}-{uniquePart}";
    }
}