using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IRoomService : IBaseService<Room, RoomResponse, RoomRequest>
{
    Task<BaseListResponse<RoomResponse>> GetListRoom(int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm, Guid companyId);
    Task<bool> HasCompanyManagerPermission(Guid companyId);
}