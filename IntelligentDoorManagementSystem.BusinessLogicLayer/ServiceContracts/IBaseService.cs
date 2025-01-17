using System.Linq.Expressions;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;


namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IBaseService<TEntity, TRequest, TResponse> 
    where TEntity : BaseEntity 
    where TRequest : class
    where TResponse : class
{
    Task<BaseResponse<List<TResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BaseResponse<TResponse>> GetByIdAsync(Guid id);
    Task<BaseResponse<List<TResponse>>> GetByIdsAsync(List<Guid> ids);
    Task<BaseResponse<TResponse>> CreateAsync(TRequest request);
    Task<BaseResponse<List<TResponse>>> CreateRangeAsync(List<TRequest> requests);
    Task<BaseResponse<TResponse>> UpdateAsync(Guid id, TRequest request);
    Task<BaseResponse<bool>> UpdateRangeAsync(List<TRequest> requests);
    Task<BaseResponse<bool>> DeleteAsync(Guid id);
    Task<BaseResponse<bool>> DeleteRangeAsync(List<Guid> ids);
    Task<BaseListResponse<TResponse>> GetPagedListAsync(
        Expression<Func<TEntity, bool>> filter = null,
        string orderBy = null,
        string includeProperties = null,
        int pageIndex = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);
}

