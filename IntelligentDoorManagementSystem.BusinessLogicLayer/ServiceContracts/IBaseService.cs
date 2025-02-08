using System.Linq.Expressions;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IBaseService<TEntity, TResponse, T>
    where TEntity : BaseEntity
    where TResponse : class
    where T : class
{
    Task<BaseResponse<List<TResponse>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<BaseResponse<TResponse>> GetByIdAsync(Guid id);
    Task<BaseResponse<List<TResponse>>> GetByIdsAsync(List<Guid> ids);
    Task<BaseResponse<TResponse>> CreateAsync(T entity);
    Task<BaseResponse<List<TResponse>>> CreateRangeAsync(List<T> entities);
    Task<BaseResponse<TResponse>> UpdateAsync(Guid id, T entity);
    Task<BaseResponse<bool>> DeleteAsync(Guid id);
    Task<BaseResponse<bool>> DeleteRangeAsync(List<Guid> ids);
    Task<BaseListResponse<TResponse>> GetPagedListAsync(
        Expression<Func<TEntity, bool>> filter = null,
        string searchTerm = "",
        string orderBy = null,
        string includeProperties = null,
        int pageIndex = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default
    );
}
