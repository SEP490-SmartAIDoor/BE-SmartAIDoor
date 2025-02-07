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

        [HttpPost]
        public override async Task<ActionResult<BaseResponse<OrderResponseModel>>> Create(
            [FromBody] OrderRequestModel request)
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

                var response = await _service.CreateAsync(request);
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

        [HttpGet]
        public override async Task<ActionResult<BaseResponse<List<OrderResponseModel>>>> GetAll(
            CancellationToken cancellationToken = default)
        {
            var response = await _orderService.GetAllAsync(cancellationToken);
            if (!response.Success)
                return BadRequest(response);
            return Ok(response);
        }

        [HttpGet("{orderId}")]
        public async Task<ActionResult<BaseResponse<OrderResponseModel>>> GetOrderById(Guid orderId)
        {
            var response = await _orderService.GetOrderByIdAsync(orderId);
            if (!response.Success)
                return NotFound(response);
            return Ok(response);
        }

        [HttpGet("user/{userId}")]
        public async Task<ActionResult<BaseResponse<List<OrderResponseModel>>>> GetOrdersByUserId(Guid userId)
        {
            var response = await _orderService.GetOrdersByUserIdAsync(userId);
            if (!response.Success)
                return NotFound(response);
            return Ok(response);
        }

        [HttpGet("paged")]
        public override async Task<ActionResult<BaseListResponse<OrderResponseModel>>> GetPaged(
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
    }
}