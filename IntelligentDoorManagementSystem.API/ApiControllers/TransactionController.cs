using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionController : ControllerBase
    {
        private readonly ITransactionService _transactionService;

        public TransactionController(ITransactionService transactionService)
        {
            _transactionService = transactionService;
        }

        [HttpPost]
        public async Task<ActionResult<BaseResponse<Transaction>>> CreateTransaction([FromBody] Transaction transaction)
        {
            var response = await _transactionService.CreateTransactionAsync(transaction);
            return response.Success ? Ok(response) : BadRequest(response);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BaseResponse<Transaction>>> GetTransactionById(Guid id)
        {
            var response = await _transactionService.GetTransactionByIdAsync(id);
            return response.Success ? Ok(response) : NotFound(response);
        }

        [HttpGet]
        public async Task<ActionResult<BaseListResponse<Transaction>>> GetAllTransactions([FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 10)
        {
            var response = await _transactionService.GetAllTransactionsAsync(pageIndex, pageSize);
            return response.Success ? Ok(response) : BadRequest(response);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<BaseResponse<Transaction>>> UpdateTransaction(Guid id, [FromBody] Transaction transaction)
        {
            var response = await _transactionService.UpdateTransactionAsync(id, transaction);
            return response.Success ? Ok(response) : NotFound(response);
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<BaseResponse<bool>>> DeleteTransaction(Guid id)
        {
            var response = await _transactionService.DeleteTransactionAsync(id);
            return response.Success ? Ok(response) : NotFound(response);
        }
    }
}
