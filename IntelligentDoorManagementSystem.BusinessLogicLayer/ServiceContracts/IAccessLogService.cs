using BusinessLogicLayer.Models.Responses.AccessLogResponse;

namespace BusinessLogicLayer.ServiceContracts;

public interface IAccessLogService
{
    Task<BaseListResponse<AccessLogResponse>> GetAccessLogsByGateId(Guid gateId, int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm);
    Task<BaseResponse<AccessLogResponse>> GetAccessLogDetail(Guid accessLogId);
}