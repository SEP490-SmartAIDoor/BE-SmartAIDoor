using System.Runtime;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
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

        [Authorize]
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
                return StatusCode(500, BaseResponse<OrderResponse>.ErrorResult("Internal server error"));
            }
        }

        [Authorize]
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
                return StatusCode(500, BaseResponse<List<OrderResponse>>.ErrorResult("Lỗi hệ thống."));
            }
        }

        [Authorize]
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
                return StatusCode(500, BaseResponse<OrderResponse>.ErrorResult("Lỗi hệ thống."));
            }
        }

        [Authorize]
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
                return StatusCode(500, BaseResponse<List<OrderResponse>>.ErrorResult("Lỗi hệ thống."));
            }
        }

        [Authorize]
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
                    return BadRequest(
                        BaseListResponse<OrderResponse>.ErrorResult("Thông tin phân trang không hợp lệ."));

                var response =
                    await _orderService.GetPagedOrdersAsync(pageIndex, pageSize, searchTerm, orderBy,
                        cancellationToken);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, BaseListResponse<OrderResponse>.ErrorResult("Lỗi hệ thống."));
            }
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
                return BadRequest(
                    BaseListResponse<
                            SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.
                            OrderResponse>
                        .ErrorResult(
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
                return BadRequest(
                    BaseResponse<
                            SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.
                            OrderResponse>
                        .ErrorResult(
                            e.Message,
                            new List<string> { e.ToString() }
                        ));
            }
        }
        
        [HttpGet("user")]
        public async Task<IActionResult> GetOrdersbyUser(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string sortBy = "",
            [FromQuery] string sortDirection = "asc",
            [FromQuery] string searchTerm = "")
        {
            try
            {
                var response = await _orderService.GetOrdersbyUser(pageNumber, pageSize, sortBy, sortDirection, searchTerm);
                return Ok(response);
            }
            catch (Exception e)
            {
                return BadRequest(
                    BaseListResponse<
                            SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.
                            OrderResponse>
                        .ErrorResult(
                            $"Error retrieving order: {e.Message}",
                            new List<string> { e.ToString() }
                        ));
            }
        }

        // [HttpGet("{companyId:guid}")]
        // public async Task<ActionResult<BaseResponse<List<OrderResponse>>>> GetActiveOrdersByCompanyId(Guid companyId)
        // {
        //     try
        //     {
        //         if (companyId == Guid.Empty)
        //             return BadRequest(BaseResponse<List<OrderResponse>>.ErrorResult("Mã công ty không hợp lệ."));
        //
        //         var response = await _orderService.GetActiveOrdersByCompanyIdAsync(companyId);
        //         if (!response.Success)
        //             return NotFound(response);
        //
        //         return Ok(response);
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Lỗi khi lấy danh sách đơn hàng hợp lệ theo CompanyId.");
        //         return StatusCode(500, BaseResponse<List<OrderResponse>>.ErrorResult("Lỗi hệ thống."));
        //     }
        // }
    }
}