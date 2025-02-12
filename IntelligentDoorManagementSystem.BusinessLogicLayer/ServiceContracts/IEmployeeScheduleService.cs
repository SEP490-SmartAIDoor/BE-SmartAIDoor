using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IEmployeeScheduleService
{
    Task<BaseResponse<List<EmployeeScheduleResponse>>> CreateBatchAsync(
        List<CreateOrUpdateEmployeeScheduleRequest> requests);

    Task<BaseResponse<EmployeeScheduleResponse>> UpdateAsync(
        Guid scheduleId,
        CreateOrUpdateEmployeeScheduleRequest request);
}