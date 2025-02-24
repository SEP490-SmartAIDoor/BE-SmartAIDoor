using AutoMapper;
using System.Linq.Dynamic.Core;
using AutoMapper.QueryableExtensions;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class AccessLogService : IAccessLogService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AccessLogService(IUnitOfWork unitOfWork, IMapper mapper, IHttpContextAccessor httpContextAccessor)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<BaseListResponse<AccessLogResponse>> GetAccessLogsByGateId(Guid gateId, int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm)
    {
        var currentUserId = GetCurrentUserId();
        var accessLogRepository = _unitOfWork.GetRepositoryByEntity<AccessLog>();
        var query = accessLogRepository.GetQueryable()
            .AsNoTracking()
            .Where(a => a.GateID == gateId && !a.IsDeleted)
            .Where(a => a.Gate.GateAssignments.Any(ga =>
                ga.Room.Location.Company.Organization.UserID == currentUserId));

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(a =>
                a.EmployeeFace.FaceImageURL.Contains(searchTerm) ||
                (a.Employee != null && a.Employee.EmployeeName.Contains(searchTerm)));
        }

        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }
        else
        {
            query = query.OrderByDescending(a => a.CreatedDate);
        }

        var totalCount = await query.CountAsync();

        var accessLogs = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ProjectTo<AccessLogResponse>(_mapper.ConfigurationProvider)
            .ToListAsync();

        return BaseListResponse<AccessLogResponse>.SuccessResult(
            accessLogs,
            totalCount,
            pageSize,
            pageNumber,
            "Get accesslogs successfully"
        );
    }
    
    public async Task<BaseResponse<AccessLogResponse>> GetAccessLogDetail(Guid accessLogId)
    {
        var accessLogRepository = _unitOfWork.GetRepositoryByEntity<AccessLog>();

        var query = accessLogRepository.GetQueryable()
            .AsNoTracking()
            .Where(a => a.Id == accessLogId && !a.IsDeleted);

        var accessLogDetail = await query
            .ProjectTo<AccessLogResponse>(_mapper.ConfigurationProvider)
            .FirstOrDefaultAsync();

        if (accessLogDetail == null)
        {
            return BaseResponse<AccessLogResponse>.ErrorResult("Access log not found.");
        }

        return BaseResponse<AccessLogResponse>.SuccessResult(
            accessLogDetail,
            "Get access log detail successfully"
        );
    }


    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }
}