using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface ITransactionService
    {
        Task<BaseResponse<Transaction>> CreateTransactionAsync(Transaction transaction);
        Task<BaseResponse<Transaction>> GetTransactionByIdAsync(Guid id);
        Task<BaseListResponse<Transaction>> GetAllTransactionsAsync(int pageIndex, int pageSize);
        Task<BaseResponse<Transaction>> UpdateTransactionAsync(Guid id, Transaction transaction);
        Task<BaseResponse<bool>> DeleteTransactionAsync(Guid id);
    }
}