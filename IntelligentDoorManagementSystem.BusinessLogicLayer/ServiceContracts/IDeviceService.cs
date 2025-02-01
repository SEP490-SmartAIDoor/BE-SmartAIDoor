using BusinessLogicLayer.Models.Requests.DeviceRequest;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IDeviceService : IBaseService<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest>
{
    Task<BaseResponse<DeviceDetailResponse>> AssignBatchToGateAsync(Guid id, List<AssignDeviceBatchRequest> batchRequest);
}