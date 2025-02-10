using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IEmployeeScheduleService : IBaseService<EmployeeSchedule, EmployeeScheduleResponse,
    CreateOrUpdateEmployeeScheduleRequest>
{
    Task<BaseResponse<List<EmployeeScheduleResponse>>> CreateBatchAsync(
        CreateOrUpdateEmployeeScheduleRequest request);

    Task<BaseResponse<List<EmployeeScheduleResponse>>> UpdateBatchAsync(
        Guid scheduleId,
        CreateOrUpdateEmployeeScheduleRequest request);
}