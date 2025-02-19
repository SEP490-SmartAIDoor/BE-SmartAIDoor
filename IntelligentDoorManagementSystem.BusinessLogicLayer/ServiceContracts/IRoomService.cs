using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;

namespace BusinessLogicLayer.ServiceContracts;

public interface IRoomService
{
    Task<BaseListResponse<RoomResponse>> GetListRoom(int pageNumber, int pageSize, string sortBy, string searchTerm, Guid locationId);
}