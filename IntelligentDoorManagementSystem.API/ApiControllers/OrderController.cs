using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrderController : BaseController<Order, OrderResponse, OrderRequest>
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<OrderController> _logger;

        public OrderController(IOrderService orderService, ILogger<OrderController> logger)
            : base(orderService, logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        [HttpPost]
        public override async Task<ActionResult<BaseResponse<OrderResponse>>> Create(
            [FromBody] OrderRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(
                        BaseResponse<OrderResponse>.ErrorResult(
                            "Invalid request",
                            ModelState
                                .Values.SelectMany(v => v.Errors)
                                .Select(e => e.ErrorMessage)
                                .ToList()
                        )
                    );
                }

                var response = await _service.CreateAsync(request);
                if (!response.Success)
                    return BadRequest(response);

                return CreatedAtAction(nameof(GetById), new { id = response.Data.Id }, response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateOrder");
                return StatusCode(500, BaseResponse<OrderResponse>.ErrorResult("Internal server error"));
            }
        }

        [HttpGet]
        public override async Task<ActionResult<BaseResponse<List<OrderResponse>>>> GetAll(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _orderService.GetAllAsync(cancellationToken);
                if (!response.Success)
                    return NotFound(response);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách đơn hàng.");
                return StatusCode(500, BaseResponse<List<OrderResponse>>.ErrorResult("Lỗi hệ thống."));
            }
        }

        [HttpGet("{orderId:guid}")]
        public async Task<ActionResult<BaseResponse<OrderResponse>>> GetOrderById(Guid orderId)
        {
            try
            {
                if (orderId == Guid.Empty)
                    return BadRequest(BaseResponse<OrderResponse>.ErrorResult("Mã đơn hàng không hợp lệ."));

                var response = await _orderService.GetOrderByIdAsync(orderId);
                if (!response.Success)
                    return NotFound(response);
                
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông tin đơn hàng với ID: {OrderId}", orderId);
                return StatusCode(500, BaseResponse<OrderResponse>.ErrorResult("Lỗi hệ thống."));
            }
        }

        [HttpGet("user/{userId:guid}")]
        public async Task<ActionResult<BaseResponse<List<OrderResponse>>>> GetOrdersByUserId(Guid userId)
        {
            try
            {
                if (userId == Guid.Empty)
                    return BadRequest(BaseResponse<List<OrderResponse>>.ErrorResult("Mã người dùng không hợp lệ."));

                var response = await _orderService.GetOrdersByUserIdAsync(userId);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách đơn hàng của người dùng với ID: {UserId}", userId);
                return StatusCode(500, BaseResponse<List<OrderResponse>>.ErrorResult("Lỗi hệ thống."));
            }
        }

        [HttpGet("paged")]
        public override async Task<ActionResult<BaseListResponse<OrderResponse>>> GetPaged(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string searchTerm = "",
            [FromQuery] string orderBy = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (pageIndex < 1 || pageSize < 1)
                    return BadRequest(BaseListResponse<OrderResponse>.ErrorResult("Thông tin phân trang không hợp lệ."));

                var response = await _orderService.GetPagedOrdersAsync(pageIndex, pageSize, searchTerm, orderBy, cancellationToken);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách đơn hàng theo phân trang.");
                return StatusCode(500, BaseListResponse<OrderResponse>.ErrorResult("Lỗi hệ thống."));
            }
        }
    }
}