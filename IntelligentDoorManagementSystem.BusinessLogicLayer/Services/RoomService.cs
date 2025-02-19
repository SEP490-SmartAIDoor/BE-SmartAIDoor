using System.Linq.Dynamic.Core;
using AutoMapper;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class RoomService : IRoomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public RoomService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }
    
    public async Task<BaseListResponse<RoomResponse>> GetListRoom(int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm, Guid companyId)
    {
        var roomRepository = _unitOfWork.GetRepositoryByEntity<Room>();
        var query = roomRepository.GetQueryable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(r => r.RoomType.ToString().Contains(searchTerm) || r.RoomNumber.Contains(searchTerm));
        query = query.Where(r => r.Location.CompanyID == companyId && r.IsDeleted == false);
        query = query.OrderByDescending(r => r.CreatedDate);
        var totalCount = await query.CountAsync();
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }
        query = query.Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);
        var rooms = await query.ToListAsync();
        var mappedRoom = _mapper.Map<IEnumerable<RoomResponse>>(rooms);
        return BaseListResponse<RoomResponse>.SuccessResult(
            mappedRoom.ToList(),
            totalCount,
            pageSize,
            pageNumber,
            "Get rooms successfully"
        );
    }
}