using System.IO.Compression;
using System.Linq.Expressions;
using System.Text;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public abstract class BaseService<TEntity, TResponse, T> : IBaseService<TEntity, TResponse, T>
    where TEntity : BaseEntity
    where TResponse : class
    where T : class
{
    protected readonly IUnitOfWork _unitOfWork;
    protected readonly IMapper _mapper;
    protected readonly ILogger<BaseService<TEntity, TResponse, T>> _logger;
    protected readonly IBaseRepository<TEntity> _repository;
    protected readonly IDistributedCache _cache;
    protected readonly string _entityName;
    protected readonly TimeSpan _cacheExpiration;
    protected readonly JsonSerializerSettings _jsonSettings;

    protected BaseService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BaseService<TEntity, TResponse, T>> logger,
        IDistributedCache cache,
        TimeSpan? cacheExpiration = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _repository = _unitOfWork.GetRepositoryByEntity<TEntity>();
        _cache = cache;
        _entityName = typeof(TEntity).Name.ToLower();
        _cacheExpiration = cacheExpiration ?? TimeSpan.FromMinutes(1);
        _jsonSettings = new JsonSerializerSettings
        {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
            DateTimeZoneHandling = DateTimeZoneHandling.Local
        };
    }

    #region Cache Operations

    protected virtual string GetAllItemsCacheKey() => $"all_{_entityName}";
    protected virtual string GetItemCacheKey(Guid id) => $"{_entityName}_{id}";

    protected async Task<T> GetFromCacheOrDatabase<T>(
        string cacheKey,
        Func<Task<T>> getDatabaseData)
    {
        try
        {
            var cachedData = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedData))
            {
                // Decompress và deserialize
                var decompressedData = Decompress(cachedData);
                return JsonConvert.DeserializeObject<T>(decompressedData, _jsonSettings);
            }

            var data = await getDatabaseData();
            if (data != null)
            {
                var serializedData = JsonConvert.SerializeObject(data, _jsonSettings);
                var compressedData = Compress(serializedData);

                var options = new DistributedCacheEntryOptions()
                    .SetAbsoluteExpiration(_cacheExpiration);

                await _cache.SetStringAsync(cacheKey, compressedData, options);
                await AddCacheKey(cacheKey);
            }

            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error accessing cache");
            return await getDatabaseData();
        }
    }

    protected async Task InvalidateCache(params string[] keys)
    {
        try
        {
            var tasks = keys.Select(key => _cache.RemoveAsync(key));
            await Task.WhenAll(tasks);
            _logger.LogInformation("Cache invalidated for keys: {Keys}", string.Join(", ", keys));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invalidating cache for keys: {Keys}", string.Join(", ", keys));
        }
    }

    #endregion

    #region Get Methods

    public virtual async Task<BaseResponse<List<TResponse>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cacheKey = GetAllItemsCacheKey();
            var responses = await GetFromCacheOrDatabase<List<TResponse>>(
                cacheKey,
                async () =>
                {
                    var entities = await _repository.GetAll(cancellationToken);
                    return _mapper.Map<List<TResponse>>(entities);
                });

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
            var cacheKey = GetItemCacheKey(id);
            var response = await GetFromCacheOrDatabase<TResponse>(
                cacheKey,
                async () =>
                {
                    var entity = await _repository.GetById(id);
                    return _mapper.Map<TResponse>(entity);
                });

            if (response == null)
                return BaseResponse<TResponse>.ErrorResult($"{typeof(TEntity).Name} not found");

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
            return BaseResponse<List<TResponse>>.ErrorResult(
                $"Error retrieving {typeof(TEntity).Name} list"
            );
        }
    }

    public virtual async Task<BaseListResponse<TResponse>> GetPagedListAsync(
        Expression<Func<TEntity, bool>> filter = null,
        string searchTerm = "",
        string orderBy = null,
        string includeProperties = null,
        int pageIndex = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var cacheKey = GetPagedCacheKey(pageIndex, pageSize, filter?.ToString(), orderBy);

            var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<TResponse>>(
                cacheKey,
                async () =>
                {
                    var query = _repository.GetQueryable(cancellationToken);

                    // Apply default filter for non-deleted items
                    query = query.Where(e => !e.IsDeleted);

                    if (!string.IsNullOrWhiteSpace(searchTerm))
                    {
                        // Lưu ý: Đoạn này bạn cần override trong các service con
                        // vì mỗi entity sẽ có các trường search khác nhau
                        searchTerm = searchTerm.Trim().ToLower();
                        Expression<Func<TEntity, bool>> searchFilter = BuildSearchTermFilter(searchTerm);
                        if (searchFilter != null)
                        {
                            query = query.Where(searchFilter);
                        }
                    }

                    // Apply custom filter
                    if (filter != null)
                    {
                        query = query.Where(filter);
                    }

                    // Include properties
                    if (!string.IsNullOrEmpty(includeProperties))
                    {
                        foreach (var includeProperty in includeProperties.Split(
                                     new[] { ',' },
                                     StringSplitOptions.RemoveEmptyEntries))
                        {
                            query = query.Include(includeProperty.Trim());
                        }
                    }

                    // Get total count
                    var totalCount = await query.CountAsync(cancellationToken);

                    // Apply paging
                    var items = await query
                        .OrderByDescending(e => e.CreatedDate)
                        .Skip((pageIndex - 1) * pageSize)
                        .Take(pageSize)
                        .ToListAsync(cancellationToken);

                    var responses = _mapper.Map<List<TResponse>>(items);

                    return BaseListResponse<TResponse>.SuccessResult(
                        data: responses,
                        totalCount: totalCount,
                        pageSize: pageSize,
                        currentPage: pageIndex
                    );
                });

            return pagedResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPagedListAsync for {EntityType}", typeof(TEntity).Name);
            return BaseListResponse<TResponse>.ErrorResult(
                $"Error retrieving paged {typeof(TEntity).Name} list"
            );
        }
    }

    #endregion

    #region Create Methods

    public virtual async Task<BaseResponse<TResponse>> CreateAsync(T request)
    {
        try
        {
            var entity = _mapper.Map<TEntity>(request);
            entity.Code = GenerateCode(typeof(TEntity).Name.ToUpper());
            entity.CreatedDate = GetLocalTime();
            entity.IsDeleted = false;

            await _repository.AddAsync(entity);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
                return BaseResponse<TResponse>.ErrorResult($"Error saving {typeof(TEntity).Name}");

            // Invalidate cache after successful create
            await InvalidateCache(GetAllItemsCacheKey());

            var response = _mapper.Map<TResponse>(entity);
            return BaseResponse<TResponse>.SuccessResult(response, $"{typeof(TEntity).Name} created successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreateAsync for {EntityType}", typeof(TEntity).Name);
            return BaseResponse<TResponse>.ErrorResult($"Error creating {typeof(TEntity).Name}");
        }
    }

    public virtual async Task<BaseResponse<List<TResponse>>> CreateRangeAsync(List<T> entities)
    {
        try
        {
            var requests = _mapper.Map<List<TEntity>>(entities);

            // Set the code and creation date for each entity
            foreach (var request in requests)
            {
                request.Code = GenerateCode(typeof(TEntity).Name.ToUpper());
                request.CreatedDate = GetLocalTime();
                request.IsDeleted = false;
            }

            await _repository.AddRangeAsync(requests);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<List<TResponse>>.ErrorResult(
                    $"Error saving {typeof(TEntity).Name} list"
                );

            var responses = _mapper.Map<List<TResponse>>(requests);
            return BaseResponse<List<TResponse>>.SuccessResult(
                responses,
                $"{typeof(TEntity).Name} list created successfully"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error in CreateRangeAsync for {EntityType}",
                typeof(TEntity).Name
            );
            return BaseResponse<List<TResponse>>.ErrorResult(
                $"Error creating {typeof(TEntity).Name} list"
            );
        }
    }

    #endregion

    #region Update Methods

    public virtual async Task<BaseResponse<TResponse>> UpdateAsync(Guid id, T request)
    {
        try
        {
            var existingEntity = await _repository.GetById(id);
            if (existingEntity == null)
                return BaseResponse<TResponse>.ErrorResult($"{typeof(TEntity).Name} not found");

            _mapper.Map(request, existingEntity);
            existingEntity.LastUpdatedDate = GetLocalTime();

            await _repository.UpdateAsync(existingEntity);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
                return BaseResponse<TResponse>.ErrorResult($"Error saving {typeof(TEntity).Name}");

            // Invalidate cache after successful update
            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            var response = _mapper.Map<TResponse>(existingEntity);
            return BaseResponse<TResponse>.SuccessResult(response, $"{typeof(TEntity).Name} updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateAsync for {EntityType} with ID {Id}", typeof(TEntity).Name, id);
            return BaseResponse<TResponse>.ErrorResult($"Error updating {typeof(TEntity).Name}");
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

            // Invalidate cache after successful delete
            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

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
                return BaseResponse<bool>.ErrorResult(
                    $"Error deleting {typeof(TEntity).Name} list"
                );

            return BaseResponse<bool>.SuccessResult(
                true,
                $"{typeof(TEntity).Name} list deleted successfully"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error in DeleteRangeAsync for {EntityType}",
                typeof(TEntity).Name
            );
            return BaseResponse<bool>.ErrorResult($"Error deleting {typeof(TEntity).Name} list");
        }
    }

    #endregion

    #region Support Method

    protected virtual string GenerateCode(string prefix, int length = 6)
    {
        try
        {
            // Get current date components
            var now = DateTime.Now;
            var year = now.Year.ToString().Substring(2); // Get last 2 digits of year
            var month = now.Month.ToString().PadLeft(2, '0');
            var day = now.Day.ToString().PadLeft(2, '0');

            // Get current count of entities for today
            var today = now.Date;
            var tomorrow = today.AddDays(1);
            var currentCount = _repository
                .GetQueryable()
                .Count(e => e.CreatedDate >= today && e.CreatedDate < tomorrow);

            // Generate sequence number
            var sequence = (currentCount + 1).ToString().PadLeft(length, '0');

            // Format: PREFIX-YYMMDD-SEQUENCE
            return $"{prefix}-{year}{month}{day}-{sequence}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating code for {EntityType}", typeof(TEntity).Name);
            return null;
        }
    }

    protected virtual DateTime GetLocalTime()
    {
        return DateTime.Now;
    }

    private string Compress(string data)
    {
        var bytes = Encoding.UTF8.GetBytes(data);
        using var msi = new MemoryStream(bytes);
        using var mso = new MemoryStream();
        using (var gs = new GZipStream(mso, CompressionMode.Compress))
        {
            msi.CopyTo(gs);
        }

        return Convert.ToBase64String(mso.ToArray());
    }

    private string Decompress(string data)
    {
        var bytes = Convert.FromBase64String(data);
        using var msi = new MemoryStream(bytes);
        using var mso = new MemoryStream();
        using (var gs = new GZipStream(msi, CompressionMode.Decompress))
        {
            gs.CopyTo(mso);
        }

        return Encoding.UTF8.GetString(mso.ToArray());
    }

    protected virtual string GetPagedCacheKey(
        int pageIndex,
        int pageSize,
        string filterString = null,
        string orderBy = null,
        string searchTerm = null)
    {
        var key = $"paged_{_entityName}_p{pageIndex}_s{pageSize}";

        if (!string.IsNullOrEmpty(filterString))
        {
            // Create a deterministic hash of the filter string
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(filterString));
                var hash = Convert.ToBase64String(hashBytes).Substring(0, 8);
                key += $"_f{hash}";
            }
        }

        if (!string.IsNullOrEmpty(searchTerm))
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(searchTerm));
                var hash = Convert.ToBase64String(hashBytes).Substring(0, 8);
                key += $"_st{hash}";
            }
        }

        if (!string.IsNullOrEmpty(orderBy))
        {
            key += $"_o{orderBy}";
        }

        return key;
    }

    protected async Task InvalidatePagedCache()
    {
        try
        {
            // Thay vì tìm kiếm key theo pattern (không hiệu quả với Redis),
            // hãy sử dụng một danh sách các key đã được lưu trữ

            // Ví dụ: Sử dụng một key chung để lưu trữ các key cache của entity
            string entityCacheKeysKey = $"{_entityName}_cache_keys";

            // Lấy danh sách các key
            var cachedKeys = await _cache.GetStringAsync(entityCacheKeysKey);

            if (!string.IsNullOrEmpty(cachedKeys))
            {
                var keys = JsonConvert.DeserializeObject<List<string>>(cachedKeys);

                if (keys != null && keys.Any())
                {
                    await InvalidateCache(keys.ToArray());

                    // Xóa danh sách key sau khi invalidate
                    await _cache.RemoveAsync(entityCacheKeysKey);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invalidating paged cache for {EntityType}", typeof(TEntity).Name);
        }
    }

    // Khi set cache, thêm key vào danh sách
    protected async Task AddCacheKey(string cacheKey)
    {
        try
        {
            string entityCacheKeysKey = $"{_entityName}_cache_keys";

            // Lấy danh sách hiện tại
            var cachedKeys = await _cache.GetStringAsync(entityCacheKeysKey);
            var keys = string.IsNullOrEmpty(cachedKeys)
                ? new List<string>()
                : JsonConvert.DeserializeObject<List<string>>(cachedKeys);

            // Thêm key mới nếu chưa tồn tại
            if (keys != null && !keys.Contains(cacheKey))
            {
                keys.Add(cacheKey);

                // Lưu lại danh sách
                await _cache.SetStringAsync(
                    entityCacheKeysKey,
                    JsonConvert.SerializeObject(keys),
                    new DistributedCacheEntryOptions().SetAbsoluteExpiration(TimeSpan.FromDays(1))
                );
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding cache key for {EntityType}", typeof(TEntity).Name);
        }
    }

    private async Task<List<string>> GetCacheKeysByPattern(string pattern)
    {
        try
        {
            // Note: In a real implementation, you would need to implement this
            // method based on your specific Redis setup to get keys by pattern
            return new List<string>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting cache keys by pattern");
            return new List<string>();
        }
    }

    protected virtual Expression<Func<TEntity, bool>> BuildSearchTermFilter(string searchTerm)
    {
        // Method này sẽ được override ở các service con
        // để implement logic search cụ thể cho từng entity
        return null;
    }

    #endregion
}