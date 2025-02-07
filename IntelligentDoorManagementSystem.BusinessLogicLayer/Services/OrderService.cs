using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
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
        private readonly IHttpContextAccessor _httpContextAccessor;

        public OrderService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<OrderService> logger,
            IHttpContextAccessor httpContextAccessor
        ) : base(unitOfWork, mapper, logger)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public override async Task<BaseResponse<OrderResponseModel>> CreateAsync(OrderRequestModel request)
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var userPersonName = await GetUserPersonName(currentUserId);

                // 🔹 Fetch subscriptions
                var subscriptions = await _unitOfWork
                    .GetRepositoryByEntity<Subscription>()
                    .GetQueryable()
                    .Where(s => request.SubscriptionIDs.Contains(s.Id) && !s.IsDeleted)
                    .ToListAsync();

                if (!subscriptions.Any())
                {
                    return BaseResponse<OrderResponseModel>.ErrorResult("No valid subscriptions found.");
                }

                // 🔹 Calculate total price from selected subscriptions
                var totalPrice = subscriptions.Sum(s => s.TotalPrice);

                // 🔹 Create Order
                var order = new Order
                {
                    Id = Guid.NewGuid(),
                    UserID = Guid.Parse(currentUserId),
                    Code = GenerateCode("ORD"),
                    TotalPrice = totalPrice,
                    OrderStatus = OrderStatus.PENDING,
                    CreatedBy = userPersonName,
                    LastUpdatedBy = userPersonName,
                    CreatedDate = DateTime.UtcNow,
                    LastUpdatedDate = DateTime.UtcNow
                };

                // 🔹 Create OrderSubscription entries
                order.OrderSubscriptions = subscriptions.Select(s => new OrderSubscription
                {
                    OrderId = order.Id,
                    SubscriptionId = s.Id
                }).ToList();

                // 🔹 Save Order
                await _unitOfWork.GetRepositoryByEntity<Order>().AddAsync(order);
                await _unitOfWork.SaveChangesAsync();

                var response = _mapper.Map<OrderResponseModel>(order);
                return BaseResponse<OrderResponseModel>.SuccessResult(response, "Order created successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateOrderAsync");
                return BaseResponse<OrderResponseModel>.ErrorResult("Error creating order.");
            }
        }

        public async Task<BaseResponse<List<OrderResponseModel>>> GetOrdersByUserIdAsync(Guid userId)
        {
            try
            {
                var orders = await _repository
                    .GetQueryable()
                    .Where(o => o.UserID == userId)
                    .ToListAsync();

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
            var user = await _unitOfWork
                .GetRepositoryByEntity<ApplicationUser>()
                .GetQueryable()
                .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found.");
            }

            return user.PersonName;
        }

        protected virtual string GenerateCode(string entityPrefix, int length = 6)
        {
            var now = DateTime.UtcNow;
            var sequence = Guid.NewGuid().ToString().Substring(0, length);
            return $"{entityPrefix}-{now:ddMMyyyy}-{sequence}";
        }

        public async Task<BaseResponse<OrderResponseModel>> GetOrderByIdAsync(Guid orderId)
        {
            try
            {
                var order = await _repository
                    .GetQueryable()
                    .Include(o => o.OrderSubscriptions) // Nếu có quan hệ với Subscription
                    .FirstOrDefaultAsync(o => o.Id == orderId);

                if (order == null)
                {
                    return BaseResponse<OrderResponseModel>.ErrorResult("Order not found.");
                }

                var response = _mapper.Map<OrderResponseModel>(order);
                return BaseResponse<OrderResponseModel>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetOrderByIdAsync");
                return BaseResponse<OrderResponseModel>.ErrorResult("Error retrieving order.");
            }
        }

        public async Task<BaseListResponse<OrderResponseModel>> GetPagedOrdersAsync(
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
                {
                    query = query.Where(o => o.Code.Contains(searchTerm) || o.ApplicationUser.PersonName.Contains(searchTerm));
                }

                if (!string.IsNullOrEmpty(orderBy))
                {
                    switch (orderBy.ToLower())
                    {
                        case "date":
                            query = query.OrderBy(o => o.CreatedDate);
                            break;
                        case "status":
                            query = query.OrderBy(o => o.OrderStatus);
                            break;
                        default:
                            query = query.OrderBy(o => o.CreatedDate);
                            break;
                    }
                }

                var totalCount = await query.CountAsync();
                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                var orders = await query
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var responses = _mapper.Map<List<OrderResponseModel>>(orders);

                return BaseListResponse<OrderResponseModel>.SuccessResult(
                    data: responses,
                    totalCount: totalCount,
                    pageSize: pageSize,
                    currentPage: pageIndex
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPagedOrdersAsync");
                return BaseListResponse<OrderResponseModel>.ErrorResult("Error retrieving orders.");
            }
        }
    }
}