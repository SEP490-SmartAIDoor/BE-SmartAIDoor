using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseController<TEntity, TResponse, T, TService> : ControllerBase
    where TEntity : BaseEntity
    where TResponse : class
    where T : class
    where TService : IBaseService<TEntity, TResponse, T>
{
    protected readonly TService _service;
    protected readonly ILogger<BaseController<TEntity, TResponse, T, TService>> _logger;

    protected BaseController(
        TService service,
        ILogger<BaseController<TEntity, TResponse, T, TService>> logger
    )
    {
        _service = service;
        _logger = logger;
    }

    #region GET Methods

    [HttpGet]
    public virtual async Task<ActionResult<BaseResponse<List<TResponse>>>> GetAll(
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var response = await _service.GetAllAsync(cancellationToken);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetAll for {EntityType}", typeof(TEntity).Name);
            return StatusCode(
                500,
                BaseResponse<List<TResponse>>.ErrorResult("Internal server error")
            );
        }
    }

    [HttpGet("{id}")]
    public virtual async Task<ActionResult<BaseResponse<TResponse>>> GetById(Guid id)
    {
        try
        {
            var response = await _service.GetByIdAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error in GetById for {EntityType} with ID {Id}",
                typeof(TEntity).Name,
                id
            );
            return StatusCode(500, BaseResponse<TResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet("paged")]
    public virtual async Task<ActionResult<BaseListResponse<TResponse>>> GetPaged(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string searchTerm = "",
        [FromQuery] string orderBy = null,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var response = await _service.GetPagedListAsync(
                pageIndex: pageIndex,
                pageSize: pageSize,
                searchTerm: searchTerm,
                orderBy: orderBy,
                cancellationToken: cancellationToken
            );

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPaged for {EntityType}", typeof(TEntity).Name);
            return StatusCode(
                500,
                BaseListResponse<TResponse>.ErrorResult("Internal server error")
            );
        }
    }

    #endregion

    #region POST Methods

    [HttpPost]
    public virtual async Task<ActionResult<BaseResponse<TResponse>>> Create([FromBody] T entity)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    BaseResponse<TResponse>.ErrorResult(
                        "Invalid request",
                        ModelState
                            .Values.SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    )
                );
            }
            var response = await _service.CreateAsync(entity);
            if (!response.Success)
                return BadRequest(response);

            return CreatedAtAction(nameof(GetById), response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Create for {EntityType}", typeof(TEntity).Name);
            return StatusCode(500, BaseResponse<TResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost("bulk")]
    public virtual async Task<ActionResult<BaseResponse<List<TResponse>>>> CreateRange(
        [FromBody] List<T> entities
    )
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    BaseResponse<List<TResponse>>.ErrorResult(
                        "Invalid request",
                        ModelState
                            .Values.SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    )
                );
            }

            var response = await _service.CreateRangeAsync(entities);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreateRange for {EntityType}", typeof(TEntity).Name);
            return StatusCode(
                500,
                BaseResponse<List<TResponse>>.ErrorResult("Internal server error")
            );
        }
    }

    #endregion

    #region PUT Methods

    [HttpPut("{id}")]
    public virtual async Task<ActionResult<BaseResponse<TResponse>>> Update(
        Guid id,
        [FromBody] T entity
    )
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    BaseResponse<TResponse>.ErrorResult(
                        "Invalid request",
                        ModelState
                            .Values.SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    )
                );
            }

            var response = await _service.UpdateAsync(id, entity);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error in Update for {EntityType} with ID {Id}",
                typeof(TEntity).Name,
                id
            );
            return StatusCode(500, BaseResponse<TResponse>.ErrorResult("Internal server error"));
        }
    }

    #endregion

    #region DELETE Methods

    [HttpDelete("{id}")]
    public virtual async Task<ActionResult<BaseResponse<bool>>> Delete(Guid id)
    {
        try
        {
            var response = await _service.DeleteAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error in Delete for {EntityType} with ID {Id}",
                typeof(TEntity).Name,
                id
            );
            return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
        }
    }

    [HttpDelete("bulk")]
    public virtual async Task<ActionResult<BaseResponse<bool>>> DeleteRange(
        [FromBody] List<Guid> ids
    )
    {
        try
        {
            var response = await _service.DeleteRangeAsync(ids);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteRange for {EntityType}", typeof(TEntity).Name);
            return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
        }
    }

    #endregion
}
