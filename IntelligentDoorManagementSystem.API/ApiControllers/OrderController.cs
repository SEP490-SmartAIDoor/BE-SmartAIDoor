using System.Runtime;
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
            var response = await _orderService.GetAllAsync(cancellationToken);
            if (!response.Success)
                return BadRequest(response);
            return Ok(response);
        }

        [HttpGet("{orderId}")]
        public async Task<ActionResult<BaseResponse<OrderResponse>>> GetOrderById(Guid orderId)
        {
            var response = await _orderService.GetOrderByIdAsync(orderId);
            if (!response.Success)
                return NotFound(response);
            return Ok(response);
        }

        [HttpGet("user/{userId}")]
        public async Task<ActionResult<BaseResponse<List<OrderResponse>>>> GetOrdersByUserId(Guid userId)
        {
            var response = await _orderService.GetOrdersByUserIdAsync(userId);
            if (!response.Success)
                return NotFound(response);
            return Ok(response);
        }

        [HttpGet("paged")]
        public override async Task<ActionResult<BaseListResponse<OrderResponse>>> GetPaged(
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string searchTerm = "",
            [FromQuery] string orderBy = null,
            CancellationToken cancellationToken = default)
        {
            var response =
                await _orderService.GetPagedOrdersAsync(pageIndex, pageSize, searchTerm, orderBy, cancellationToken);
            if (!response.Success)
                return BadRequest(response);
            return Ok(response);
        }
        
        [HttpGet("manager")]
        public async Task<IActionResult> GetOrders(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string sortBy = "",
            [FromQuery] string sortDirection = "asc",
            [FromQuery] string searchTerm = "")
        {
            try
            {
                var response = await _orderService.GetOrders(pageNumber, pageSize, sortBy, sortDirection, searchTerm);
                return Ok(response);
            }
            catch (Exception e)
            {
                return BadRequest(BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.OrderResponse>.ErrorResult(
                    $"Error retrieving order: {e.Message}",
                    new List<string> { e.ToString() }
                ));
            }
        }
        
        [HttpGet("manager/{id}")]
        public async Task<IActionResult> GetOrderDetails(Guid id)
        {
            try
            {
                var response = await _orderService.GetOrderDetails(id);
                return Ok(response);
            }
            catch (Exception e)
            {
                return BadRequest(BaseResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.OrderResponse>.ErrorResult(
                    e.Message,
                    new List<string> { e.ToString() }
                ));
            }
        }
    }
}