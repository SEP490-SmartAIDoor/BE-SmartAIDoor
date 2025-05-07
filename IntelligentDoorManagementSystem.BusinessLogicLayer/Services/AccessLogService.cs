using AutoMapper;
using System.Linq.Dynamic.Core;
using AutoMapper.QueryableExtensions;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.AccessLogRequest;
using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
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
            .Include(l => l.Gate)
            .ThenInclude(g => g.RoomGates)
            .ThenInclude(rg => rg.Room)
            .ThenInclude(g => g.RoomGates)
            .Where(a => a.GateID == gateId && !a.IsDeleted)
            .Where(a => a.Gate.RoomGates.Any(ga =>
                ga.Room.Location.Company.Organization.UserID == currentUserId));

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(a =>
                (a.Employee != null && a.Employee.EmployeeEmail.Contains(searchTerm)) ||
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

    public async Task<BaseListResponse<AccessLogResponse>> GetAccessLogsByCompanyId(Guid companyId, int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm)
    {
        var accessLogRepository = _unitOfWork.GetRepositoryByEntity<AccessLog>();
        var query = accessLogRepository.GetQueryable()
            .AsNoTracking()
            .Include(l => l.Gate)
            .ThenInclude(g => g.RoomGates)
            .ThenInclude(rg => rg.Room)
            .Where(a => a.Employee != null
                        && a.Employee.CompanyID == companyId
                        && !a.IsDeleted);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(a =>
                (a.Employee != null && a.Employee.EmployeeEmail.Contains(searchTerm)) ||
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

    public async Task<BaseResponse<AccessLogResponse>> CreateAccessLogAsync(AccessLogRequest request)
    {
        var accessLogRepository = _unitOfWork.GetRepositoryByEntity<AccessLog>();
        var accessLog = _mapper.Map<AccessLog>(request);
        accessLog.Id = Guid.NewGuid();
        accessLog.Timestamp = DateTime.Now;
        accessLog.IsDeleted = false;
        accessLog.CreatedDate = DateTime.Now;

        await accessLogRepository.AddAsync(accessLog);
        await _unitOfWork.SaveChangesAsync();

        var loadedLog = await accessLogRepository.GetQueryable()
            .Include(a => a.Employee)
            .FirstOrDefaultAsync(a => a.Id == accessLog.Id);

        var response = _mapper.Map<AccessLogResponse>(loadedLog);

        return BaseResponse<AccessLogResponse>.SuccessResult(
            response,
            "Employee created successfully"
        );
    }
    public async Task<BaseListResponse<AccessLogResponse>> GetAccessLogsByEmployeeId(int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm)
    {
        var currentEmployeeId = GetCurrentEmployeeId();
        var accessLogRepository = _unitOfWork.GetRepositoryByEntity<AccessLog>();

        // Get employee ID based on the current user
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetQueryable()
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == currentEmployeeId);

        if (employee == null)
        {
            return BaseListResponse<AccessLogResponse>.ErrorResult(
                "Employee not found for the current user.",
                new List<string> { "No employee record associated with this user account." }
            );
        }

        var query = accessLogRepository.GetQueryable()
            .AsNoTracking()
            .Where(a => a.EmployeeID == employee.Id && !a.IsDeleted);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(a =>
                (a.Employee != null && a.Employee.EmployeeEmail.Contains(searchTerm)) ||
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
            "Get employee access logs successfully"
        );
    }

    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }
    private Guid GetCurrentEmployeeId()
    {
        return Guid.Parse(UserHelper.GetCurrentEmployeeId(_httpContextAccessor.HttpContext));
    }
}