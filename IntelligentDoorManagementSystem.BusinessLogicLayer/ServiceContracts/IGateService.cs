using BusinessLogicLayer.Models.Requests.GateRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IGateService : IBaseService<Gate, GateDetailResponse, CreateOrUpdateGateRequest>
{
    Task<BaseResponse<GateDetailResponse>> AssignBatchToRoomAsync(Guid id, List<AssignGateBatchRequest> batchRequest);
    Task<BaseResponse<UnassignGateFromRoomResponse>> UnassignGateFromRoomAsync(
        UnassignGateFromRoomRequest request);
    Task<BaseResponse<List<GateRoomAssignmentResponse>>> GetAllAssignedGatesWithRoomDetailsAsync(
        string searchTerm = null,
        CancellationToken cancellationToken = default);
    Task<BaseListResponse<GateDetailResponse>> GetGatesByRoom(Guid roomId, int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm);
}