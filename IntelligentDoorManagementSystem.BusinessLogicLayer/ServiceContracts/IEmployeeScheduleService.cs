using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.EmployeeScheduleRequest;
using DataAccessLayer.Enums;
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
    Task<BaseResponse<EmployeeScheduleResponse>> CustomerGetByIdAsync(Guid id, ApprovalStatus? approvalStatus);
    Task<BaseResponse<EmployeeScheduleResponse>> EmployeeGetByIdAsync(Guid id);
    Task<BaseResponse<List<EmployeeScheduleResponse>>> GetEmployeeSchedulesAsync(
        DateTime startDate,
        DateTime endDate,
        ApprovalStatus? approvalStatus);
    Task<BaseResponse<bool>> DeleteAsync(Guid scheduleId);
    Task<BaseResponse<EmployeeScheduleResponse>> CreateOvertimeRequestAsync(
        CreateOvertimeRequest request);
    Task<BaseResponse<bool>> ApproveOrRejectOvertimeAsync(
        Guid scheduleId,
        bool isApproved,
        string? reason = null);
    Task<BaseListResponse<EmployeeScheduleResponse>> GetEmployeeSchedulesWithPagingAsync(
        ApprovalStatus? approvalStatus,
        int pageNumber,
        int pageSize,
        string sortBy,
        string sortDirection,
        Guid companyId);
}