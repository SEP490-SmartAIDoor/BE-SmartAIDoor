using AutoMapper;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.RepositoryContracts;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services
{
    public class OrderService : BaseService<Order, OrderResponseModel, OrderRequestModel>, IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IPaymentRepository _paymentRepository;
        private readonly ITransactionRepository _transactionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<OrderService> logger,
            IOrderRepository orderRepository,
            IPaymentRepository paymentRepository,
            ITransactionRepository transactionRepository
        )
            : base(unitOfWork, mapper, logger)
        {
            _unitOfWork = unitOfWork;
            _orderRepository = orderRepository;
            _paymentRepository = paymentRepository;
            _transactionRepository = transactionRepository;
            _mapper = mapper;
            _logger = logger;
        }

        /// <summary>
        /// Tạo đơn hàng mới
        /// </summary>
        public async Task<BaseResponse<OrderResponseModel>> CreateOrderAsync(OrderRequestModel request)
        {
            try
            {
                var order = _mapper.Map<Order>(request);
                order.OrderDate = DateTime.UtcNow;
                order.OrderStatus = OrderStatus.PENDING;

                await _orderRepository.AddAsync(order);
                await _unitOfWork.SaveChangesAsync();

                var response = _mapper.Map<OrderResponseModel>(order);
                return BaseResponse<OrderResponseModel>.SuccessResult(response, "Order created successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateOrderAsync");
                return BaseResponse<OrderResponseModel>.ErrorResult("Error creating order");
            }
        }

        /// <summary>
        /// Xử lý thanh toán cho đơn hàng
        /// </summary>
        public async Task<BaseResponse<bool>> ProcessPaymentAsync(PaymentRequestModel request)
        {
            try
            {
                var order = await _orderRepository.GetById(request.OrderId);
                if (order == null)
                    return BaseResponse<bool>.ErrorResult("Order not found");

                if (order.OrderStatus == OrderStatus.COMPLETED)
                    return BaseResponse<bool>.ErrorResult("Order has already been paid");

                // Kiểm tra xem Payment đã tồn tại chưa
                var existingPayment = await _paymentRepository.GetPaymentByOrderIdAsync(order.Id);
                if (existingPayment != null && existingPayment.Status == PaymentStatus.COMPLETED)
                    return BaseResponse<bool>.ErrorResult("Payment has already been processed");

                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    UserID = order.UserID,
                    OrderId = order.Id,
                    Amount = (decimal)order.TotalPrice,
                    Status = PaymentStatus.PENDING
                };

                await _paymentRepository.AddAsync(payment);
                await _unitOfWork.SaveChangesAsync();

                // Giả lập thanh toán thành công
                payment.Status = PaymentStatus.COMPLETED;
                await _paymentRepository.UpdateAsync(payment);
                await _unitOfWork.SaveChangesAsync();

                // Cập nhật trạng thái đơn hàng
                order.OrderStatus = OrderStatus.COMPLETED;
                await _orderRepository.UpdateAsync(order);
                await _unitOfWork.SaveChangesAsync();

                // Tạo Transaction khi thanh toán thành công
                var transaction = new Transaction
                {
                    Id = Guid.NewGuid(),
                    UserID = order.UserID,
                    OrderId = order.Id,
                    PaymentId = payment.Id,
                    Amount = payment.Amount,
                    Status = PaymentTransactionStatus.SUCCESSFUL
                };

                await _transactionRepository.AddAsync(transaction);
                await _unitOfWork.SaveChangesAsync();

                return BaseResponse<bool>.SuccessResult(true, "Payment processed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessPaymentAsync");
                return BaseResponse<bool>.ErrorResult("Error processing payment");
            }
        }

        /// <summary>
        /// Lấy danh sách đơn hàng của một User
        /// </summary>
        public async Task<BaseResponse<List<OrderResponseModel>>> GetOrdersByUserIdAsync(Guid userId)
        {
            try
            {
                var orders = await _orderRepository.GetOrdersByUserIdAsync(userId);
                var response = _mapper.Map<List<OrderResponseModel>>(orders);

                return BaseResponse<List<OrderResponseModel>>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetOrdersByUserIdAsync");
                return BaseResponse<List<OrderResponseModel>>.ErrorResult("Error retrieving user orders");
            }
        }
    }
}
