using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.RepositoryContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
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
        private readonly IHttpContextAccessor _httpContextAccessor;

        public OrderService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<OrderService> logger,
            IOrderRepository orderRepository,
            IPaymentRepository paymentRepository,
            ITransactionRepository transactionRepository,
            IHttpContextAccessor httpContextAccessor
        )
            : base(unitOfWork, mapper, logger)
        {
            _unitOfWork = unitOfWork;
            _orderRepository = orderRepository;
            _paymentRepository = paymentRepository;
            _transactionRepository = transactionRepository;
            _mapper = mapper;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<BaseResponse<OrderResponseModel>> CreateOrderAsync(OrderRequestModel request)
        {
            try
            {
                var currentUserId =
                    UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var userPersonName = await GetUserPersonName(currentUserId);

                var order = _mapper.Map<Order>(request);

                order.UserID = Guid.Parse(currentUserId);
                order.OrderDate = DateTime.UtcNow;
                order.OrderStatus = OrderStatus.PENDING;
                order.CreatedBy = userPersonName;
                order.LastUpdatedBy = userPersonName;
                order.CreatedDate = DateTime.UtcNow;
                order.LastUpdatedDate = DateTime.UtcNow;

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
    }
}