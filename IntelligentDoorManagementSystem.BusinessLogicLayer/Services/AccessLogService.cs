using AutoMapper;
using System.Linq.Dynamic.Core;
using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class AccessLogService : IAccessLogService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AccessLogService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }
    public async Task<BaseListResponse<AccessLogResponse>> GetAccessLogsByGateId(Guid gateId, int pageNumber, int pageSize, string sortBy, string sortDirection,
        string searchTerm)
    {
        var accessLogRepository = _unitOfWork.GetRepositoryByEntity<AccessLog>();
        var query = accessLogRepository.GetQueryable()
            .Include(a => a.EmployeeFace)
            .Include(a => a.Employee)
            .Where(a => a.GateID == gateId && a.IsDeleted == false);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(a =>
                a.EmployeeFace.FaceImageURL.Contains(searchTerm) ||
                (a.Employee != null && a.Employee.EmployeeName.Contains(searchTerm)));
        }
        var totalCount = await query.CountAsync();
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }
        query = query.Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);
        var accessLogs = await query.ToListAsync();
        var mappedAccessLog = _mapper.Map<IEnumerable<AccessLogResponse>>(accessLogs);
        return BaseListResponse<AccessLogResponse>.SuccessResult(
            mappedAccessLog.ToList(),
            totalCount,
            pageSize,
            pageNumber,
            "Get accesslogs successfully"
        );
    }
}