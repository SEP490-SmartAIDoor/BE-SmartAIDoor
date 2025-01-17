using System.Linq.Expressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public abstract class BaseService<TEntity, TRequest, TResponse> : IBaseService<TEntity, TRequest, TResponse>
    where TEntity : BaseEntity
    where TRequest : class
    where TResponse : class
{
    protected readonly IUnitOfWork _unitOfWork;
    protected readonly IMapper _mapper;
    protected readonly ILogger<BaseService<TEntity, TRequest, TResponse>> _logger;
    protected readonly IBaseRepository<TEntity> _repository;

    protected BaseService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BaseService<TEntity, TRequest, TResponse>> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _repository = _unitOfWork.GetRepositoryByEntity<TEntity>();
    }

    #region Get Methods

    public virtual async Task<BaseResponse<List<TResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var entities = await _repository.GetAll(cancellationToken);
            var responses = _mapper.Map<List<TResponse>>(entities);

            return BaseResponse<List<TResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetAllAsync for {EntityType}", typeof(TEntity).Name);
            return BaseResponse<List<TResponse>>.ErrorResult($"Error retrieving {typeof(TEntity).Name} list");
        }
    }

    public virtual async Task<BaseResponse<TResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            var entity = await _repository.GetById(id);
            if (entity == null)
                return BaseResponse<TResponse>.ErrorResult($"{typeof(TEntity).Name} not found");

            var response = _mapper.Map<TResponse>(entity);
            return BaseResponse<TResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetByIdAsync for {EntityType} with ID {Id}", typeof(TEntity).Name, id);
            return BaseResponse<TResponse>.ErrorResult($"Error retrieving {typeof(TEntity).Name}");
        }
    }

    public virtual async Task<BaseResponse<List<TResponse>>> GetByIdsAsync(List<Guid> ids)
    {
        try
        {
            var entities = await _repository.GetByIds(ids);
            var responses = _mapper.Map<List<TResponse>>(entities);

            return BaseResponse<List<TResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetByIdsAsync for {EntityType}", typeof(TEntity).Name);
            return BaseResponse<List<TResponse>>.ErrorResult($"Error retrieving {typeof(TEntity).Name} list");
        }
    }

    public virtual async Task<BaseListResponse<TResponse>> GetPagedListAsync(
        Expression<Func<TEntity, bool>> filter = null,
        string orderBy = null,
        string includeProperties = null,
        int pageIndex = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _repository.GetQueryable(cancellationToken);

            // Apply filter
            if (filter != null)
                query = query.Where(filter);

            // Include properties
            if (!string.IsNullOrEmpty(includeProperties))
            {
                foreach (var includeProperty in includeProperties.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    query = query.Include(includeProperty.Trim());
                }
            }

            // Apply ordering
            if (!string.IsNullOrEmpty(orderBy))
            {
                // Add your ordering logic here based on the orderBy string
                // Example: query = query.OrderBy(orderBy);
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var items = await query
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var responses = _mapper.Map<List<TResponse>>(items);

            return BaseListResponse<TResponse>.SuccessResult(
                data: responses,
                totalCount: totalCount,
                pageSize: pageSize,
                currentPage: pageIndex
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPagedListAsync for {EntityType}", typeof(TEntity).Name);
            return BaseListResponse<TResponse>.ErrorResult($"Error retrieving paged {typeof(TEntity).Name} list");
        }
    }

    #endregion

    #region Create Methods

    public virtual async Task<BaseResponse<TResponse>> CreateAsync(TRequest request)
    {
        try
        {
            var entity = _mapper.Map<TEntity>(request);
            await _repository.AddAsync(entity);
            
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<TResponse>.ErrorResult($"Error saving {typeof(TEntity).Name}");

            var response = _mapper.Map<TResponse>(entity);
            return BaseResponse<TResponse>.SuccessResult(response, $"{typeof(TEntity).Name} created successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreateAsync for {EntityType}", typeof(TEntity).Name);
            return BaseResponse<TResponse>.ErrorResult($"Error creating {typeof(TEntity).Name}");
        }
    }

    public virtual async Task<BaseResponse<List<TResponse>>> CreateRangeAsync(List<TRequest> requests)
    {
        try
        {
            var entities = _mapper.Map<List<TEntity>>(requests);
            await _repository.AddRangeAsync(entities);
            
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<List<TResponse>>.ErrorResult($"Error saving {typeof(TEntity).Name} list");

            var responses = _mapper.Map<List<TResponse>>(entities);
            return BaseResponse<List<TResponse>>.SuccessResult(responses, $"{typeof(TEntity).Name} list created successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreateRangeAsync for {EntityType}", typeof(TEntity).Name);
            return BaseResponse<List<TResponse>>.ErrorResult($"Error creating {typeof(TEntity).Name} list");
        }
    }

    #endregion

    #region Update Methods

    public virtual async Task<BaseResponse<TResponse>> UpdateAsync(Guid id, TRequest request)
    {
        try
        {
            var existingEntity = await _repository.GetById(id);
            if (existingEntity == null)
                return BaseResponse<TResponse>.ErrorResult($"{typeof(TEntity).Name} not found");

            _mapper.Map(request, existingEntity);
            await _repository.UpdateAsync(existingEntity);
            
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<TResponse>.ErrorResult($"Error saving {typeof(TEntity).Name}");

            var response = _mapper.Map<TResponse>(existingEntity);
            return BaseResponse<TResponse>.SuccessResult(response, $"{typeof(TEntity).Name} updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateAsync for {EntityType} with ID {Id}", typeof(TEntity).Name, id);
            return BaseResponse<TResponse>.ErrorResult($"Error updating {typeof(TEntity).Name}");
        }
    }

    public virtual async Task<BaseResponse<bool>> UpdateRangeAsync(List<TRequest> requests)
    {
        try
        {
            var entities = _mapper.Map<List<TEntity>>(requests);
            _repository.UpdateRange(entities);
            
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<bool>.ErrorResult($"Error saving {typeof(TEntity).Name} list");

            return BaseResponse<bool>.SuccessResult(true, $"{typeof(TEntity).Name} list updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateRangeAsync for {EntityType}", typeof(TEntity).Name);
            return BaseResponse<bool>.ErrorResult($"Error updating {typeof(TEntity).Name} list");
        }
    }

    #endregion

    #region Delete Methods

    public virtual async Task<BaseResponse<bool>> DeleteAsync(Guid id)
    {
        try
        {
            var result = await _repository.DeleteAsync(id);
            if (!result)
                return BaseResponse<bool>.ErrorResult($"{typeof(TEntity).Name} not found");

            return BaseResponse<bool>.SuccessResult(true, $"{typeof(TEntity).Name} deleted successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteAsync for {EntityType} with ID {Id}", typeof(TEntity).Name, id);
            return BaseResponse<bool>.ErrorResult($"Error deleting {typeof(TEntity).Name}");
        }
    }

    public virtual async Task<BaseResponse<bool>> DeleteRangeAsync(List<Guid> ids)
    {
        try
        {
            var entities = await _repository.GetByIds(ids);
            _repository.DeleteRange(entities);
            
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<bool>.ErrorResult($"Error deleting {typeof(TEntity).Name} list");

            return BaseResponse<bool>.SuccessResult(true, $"{typeof(TEntity).Name} list deleted successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteRangeAsync for {EntityType}", typeof(TEntity).Name);
            return BaseResponse<bool>.ErrorResult($"Error deleting {typeof(TEntity).Name} list");
        }
    }

    #endregion
}