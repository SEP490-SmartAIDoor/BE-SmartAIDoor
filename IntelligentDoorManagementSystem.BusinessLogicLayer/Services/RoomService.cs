using System.Linq.Dynamic.Core;
using System.Security.Claims;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class RoomService : BaseService<Room, RoomResponse, RoomRequest>, IRoomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<BaseService<Room, RoomResponse, RoomRequest>> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IValidator<RoomRequest> _validator;

    public RoomService(IUnitOfWork unitOfWork, IMapper mapper, IHttpContextAccessor httpContextAccessor,
        ILogger<BaseService<Room, RoomResponse, RoomRequest>> logger, IDistributedCache cache,
        IValidator<RoomRequest> validator) : base(unitOfWork,
        mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _validator = validator;
    }

    public async Task<BaseListResponse<RoomResponse>> GetListRoom(int pageNumber, int pageSize, string sortBy,
        string sortDirection, string searchTerm, Guid companyId)
    {
        var roomRepository = _unitOfWork.GetRepositoryByEntity<Room>();
        var currentUserId = GetCurrentUserId();
        var query = roomRepository.GetQueryable()
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(r => r.Description.Contains(searchTerm) ||
                                     r.RoomNumber.Contains(searchTerm));
        }

        query = query.Include(r => r.Location)
            .ThenInclude(l => l.Company)
            .ThenInclude(c => c.Organization);

        query = query.Where(r => r.Location.CompanyID == companyId &&
                                 r.Location.Company.Organization.UserID == currentUserId &&
                                 !r.IsDeleted);

        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }
        else
        {
            query = query.OrderByDescending(r => r.CreatedDate);
        }

        var totalCount = await query.CountAsync();
        query = query.Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);

        var roomResponses = await query
            .ProjectTo<RoomResponse>(_mapper.ConfigurationProvider)
            .ToListAsync();

        return BaseListResponse<RoomResponse>.SuccessResult(
            roomResponses,
            totalCount,
            pageSize,
            pageNumber,
            "Get rooms successfully"
        );
    }

    public override async Task<BaseResponse<RoomResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            var cacheKey = GetItemCacheKey(id);
            var response = await GetFromCacheOrDatabase<RoomResponse>(
                cacheKey,
                async () =>
                {
                    var entity = await _repository.GetById(id);
                    return _mapper.Map<RoomResponse>(entity);
                });

            if (response == null)
                return BaseResponse<RoomResponse>.ErrorResult("Room not found");

            return BaseResponse<RoomResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            return BaseResponse<RoomResponse>.ErrorResult(ex.Message);
        }
    }

    public override async Task<BaseResponse<RoomResponse>> CreateAsync(RoomRequest request)
    {
        try
        {
            var validationResult = await _validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                return BaseResponse<RoomResponse>.ErrorResult($"Validation failed: {errorMessages}");
            }

            var entity = _mapper.Map<Room>(request);
            entity.Code = GenerateCode(typeof(Room).Name.ToUpper());
            entity.CreatedDate = GetLocalTime();
            entity.IsDeleted = false;

            await _repository.AddAsync(entity);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
                return BaseResponse<RoomResponse>.ErrorResult($"Error saving room!");

            await InvalidateCache(GetAllItemsCacheKey());
            var response = _mapper.Map<RoomResponse>(entity);
            return BaseResponse<RoomResponse>.SuccessResult(response, "Room created successfully");
        }
        catch (Exception ex)
        {
            return BaseResponse<RoomResponse>.ErrorResult(ex.Message);
        }
    }

    public override async Task<BaseResponse<RoomResponse>> UpdateAsync(Guid id, RoomRequest request)
    {
        try
        {
            var validationResult = await _validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                return BaseResponse<RoomResponse>.ErrorResult($"Validation failed: {errorMessages}");
            }

            var existingEntity = await _repository.GetById(id);
            if (existingEntity == null)
                return BaseResponse<RoomResponse>.ErrorResult("Room not found");

            _mapper.Map(request, existingEntity);
            existingEntity.LastUpdatedDate = GetLocalTime();

            await _repository.UpdateAsync(existingEntity);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
                return BaseResponse<RoomResponse>.ErrorResult("Error saving room");

            // Invalidate cache after successful update
            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            var response = _mapper.Map<RoomResponse>(existingEntity);
            return BaseResponse<RoomResponse>.SuccessResult(response, "Room updated successfully");
        }
        catch (Exception ex)
        {
            return BaseResponse<RoomResponse>.ErrorResult(ex.Message);
        }
    }

    public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
    {
        try
        {
            var room = await _repository.GetQueryable()
                .Include(r => r.GateAssignments)
                .ThenInclude(ga => ga.Gate)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
                return BaseResponse<bool>.ErrorResult("Room not found");

            var activeGateAssignments = room.GateAssignments
                .Where(ga =>
                    !ga.IsDeleted &&
                    ga.Gate != null &&
                    ga.Gate.Status == GateStatus.ACTIVE)
                .ToList();

            if (activeGateAssignments.Any())
            {
                return BaseResponse<bool>.ErrorResult(
                    "Cannot delete room with active gates. Please remove or deactivate gates first.");
            }

            var result = await _repository.DeleteAsync(id);

            if (!result)
                return BaseResponse<bool>.ErrorResult("Error deleting room");

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            return BaseResponse<bool>.SuccessResult(true, "Room deleted successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteAsync for Room with ID {Id}", id);
            return BaseResponse<bool>.ErrorResult($"Error deleting room: {ex.Message}");
        }
    }

    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }
}