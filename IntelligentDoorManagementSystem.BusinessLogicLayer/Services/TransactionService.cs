using AutoMapper;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace BusinessLogicLayer.Services
{
    public class TransactionService : ITransactionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<TransactionService> _logger;
        private readonly IBaseRepository<Transaction> _repository;

        public TransactionService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<TransactionService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
            _repository = _unitOfWork.GetRepositoryByEntity<Transaction>();
        }

        public async Task<BaseResponse<Transaction>> CreateTransactionAsync(Transaction transaction)
        {
            try
            {
                transaction.Id = Guid.NewGuid();
                transaction.CreatedDate = DateTime.UtcNow;

                await _repository.AddAsync(transaction);
                await _unitOfWork.SaveChangesAsync();

                return BaseResponse<Transaction>.SuccessResult(transaction, "Transaction created successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateTransactionAsync");
                return BaseResponse<Transaction>.ErrorResult("Failed to create transaction.");
            }
        }

        public async Task<BaseResponse<Transaction>> GetTransactionByIdAsync(Guid id)
        {
            try
            {
                var transaction = await _repository.GetById(id);
                if (transaction == null)
                {
                    return BaseResponse<Transaction>.ErrorResult("Transaction not found.");
                }

                return BaseResponse<Transaction>.SuccessResult(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetTransactionByIdAsync");
                return BaseResponse<Transaction>.ErrorResult("Failed to retrieve transaction.");
            }
        }

        public async Task<BaseListResponse<Transaction>> GetAllTransactionsAsync(int pageIndex, int pageSize)
        {
            try
            {
                var query = _repository.GetQueryable();
                var totalCount = await query.CountAsync();
                var transactions = await query.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToListAsync();

                return BaseListResponse<Transaction>.SuccessResult(transactions, totalCount, pageSize, pageIndex, "Transactions retrieved successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetAllTransactionsAsync");
                return BaseListResponse<Transaction>.ErrorResult("Failed to retrieve transactions.");
            }
        }

        public async Task<BaseResponse<Transaction>> UpdateTransactionAsync(Guid id, Transaction transaction)
        {
            try
            {
                var existingTransaction = await _repository.GetById(id);
                if (existingTransaction == null)
                {
                    return BaseResponse<Transaction>.ErrorResult("Transaction not found.");
                }

                _mapper.Map(transaction, existingTransaction);
                existingTransaction.LastUpdatedDate = DateTime.UtcNow;

                _repository.Update(existingTransaction);
                await _unitOfWork.SaveChangesAsync();

                return BaseResponse<Transaction>.SuccessResult(existingTransaction, "Transaction updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UpdateTransactionAsync");
                return BaseResponse<Transaction>.ErrorResult("Failed to update transaction.");
            }
        }

        public async Task<BaseResponse<bool>> DeleteTransactionAsync(Guid id)
        {
            try
            {
                var transaction = await _repository.GetById(id);
                if (transaction == null)
                {
                    return BaseResponse<bool>.ErrorResult("Transaction not found.");
                }

                await _repository.DeleteAsync(id);
                await _unitOfWork.SaveChangesAsync();

                return BaseResponse<bool>.SuccessResult(true, "Transaction deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DeleteTransactionAsync");
                return BaseResponse<bool>.ErrorResult("Failed to delete transaction.");
            }
        }
    }
}
