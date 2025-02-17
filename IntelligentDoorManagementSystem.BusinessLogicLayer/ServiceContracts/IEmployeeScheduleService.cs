using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IEmployeeScheduleService
{
    Task<BaseResponse<List<EmployeeScheduleResponse>>> CreateBatchAsync(
        List<CreateEmployeeScheduleRequest> requests);

    Task<BaseResponse<EmployeeScheduleResponse>> UpdateAsync(
        Guid scheduleId,
        UpdateEmployeeScheduleRequest request);

    Task<BaseResponse<EmployeeScheduleResponse>> GetByIdAsync(Guid id);

    Task<BaseResponse<bool>> DeleteAsync(Guid scheduleId);
}