using BusinessLogicLayer.Models.Requests.DeviceRequest;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IDeviceService : IBaseService<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest>
{
    Task<BaseResponse<List<DeviceAssignedByAdminResponse>>> GetDevicesAssignedToCustomerAsync();
    Task<BaseResponse<List<CustomerSubscriptionInfo>>> GetCustomersWithActiveSubscriptionAsync();
    Task<BaseResponse<UnassignDeviceFromGateResponse>> UnassignDeviceFromGateAsync(
        UnassignDeviceFromGateRequest request);
    Task<BaseResponse<UnassignDeviceFromCustomerResponse>> UnassignDeviceFromCustomerAsync(
        UnassignDeviceFromCustomerRequest request);
    Task<BaseResponse<List<CustomerDeviceResponse>>> GetCustomerDevicesAsync();
    Task<BaseResponse<DeviceDetailResponse>> AssignDevicesToCustomerAsync(
        List<AssignDeviceToCustomerRequest> requests);
    Task<BaseResponse<DeviceDetailResponse>> AssignBatchToGateAsync(
        Guid gateId,
        List<AssignDeviceBatchRequest> batchRequest);
    Task<BaseResponse<List<DeviceDetailResponse>>> CreateBatchAsync(
        List<CreateOrUpdateDeviceRequest> requests);
    Task<BaseResponse<List<GateDetailResponse>>> GetAllActiveGatesAsync(CancellationToken cancellationToken = default);
    Task EnableDevicesAndGatesAsync(Company company);
    Task DisableDevicesAndGatesAsync(Order order);
    Task<BaseResponse<DeviceDetailResponse>> ConfirmDeviceInstallationAsync(Guid deviceId);
    Task<BaseResponse<DeviceDetailResponse>> RestoreDeviceFromMaintenanceAsync(Guid deviceId);
    Task<BaseResponse<DeviceDetailResponse>> MoveDeviceToMaintenanceAsync(Guid deviceId);
}