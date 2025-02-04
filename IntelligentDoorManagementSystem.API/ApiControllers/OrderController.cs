using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrderController : BaseController<Order, OrderResponseModel, OrderRequestModel>
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<OrderController> _logger;

        public OrderController(IOrderService orderService, ILogger<OrderController> logger)
            : base(orderService, logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        /// <summary>
        /// Đặt mua một Subscription
        /// </summary>
        [HttpPost("create")]
        public async Task<ActionResult<BaseResponse<OrderResponseModel>>> CreateOrder([FromBody] OrderRequestModel request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(
                        BaseResponse<OrderResponseModel>.ErrorResult(
                            "Invalid request",
                            ModelState
                                .Values.SelectMany(v => v.Errors)
                                .Select(e => e.ErrorMessage)
                                .ToList()
                        )
                    );
                }

                var response = await _orderService.CreateOrderAsync(request);
                if (!response.Success)
                    return BadRequest(response);

                return CreatedAtAction(nameof(GetById), new { id = response.Data.Id }, response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateOrder");
                return StatusCode(500, BaseResponse<OrderResponseModel>.ErrorResult("Internal server error"));
            }
        }

        /// <summary>
        /// Xử lý thanh toán MoMo cho đơn hàng
        /// </summary>
        [HttpPost("process-payment")]
        public async Task<ActionResult<BaseResponse<bool>>> ProcessPayment([FromBody] PaymentRequestModel request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(
                        BaseResponse<bool>.ErrorResult(
                            "Invalid request",
                            ModelState
                                .Values.SelectMany(v => v.Errors)
                                .Select(e => e.ErrorMessage)
                                .ToList()
                        )
                    );
                }

                var response = await _orderService.ProcessPaymentAsync(request);
                if (!response.Success)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessPayment");
                return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
            }
        }

        /// <summary>
        /// Xem lịch sử đơn hàng của user
        /// </summary>
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<BaseResponse<List<OrderResponseModel>>>> GetUserOrders(Guid userId)
        {
            try
            {
                var response = await _orderService.GetOrdersByUserIdAsync(userId);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetUserOrders");
                return StatusCode(500, BaseResponse<List<OrderResponseModel>>.ErrorResult("Internal server error"));
            }
        }
    }
}
