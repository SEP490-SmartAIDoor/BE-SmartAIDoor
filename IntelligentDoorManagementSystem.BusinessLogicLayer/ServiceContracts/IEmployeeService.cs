using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;

namespace BusinessLogicLayer.ServiceContracts;

public interface IEmployeeService
{
    Task<BaseListResponse<EmployeeResponse>> GetEmployeesByCompanyIdAsync(int pageNumber, int pageSize, string sortBy,
        string sortDirection, string searchTerm, Guid companyId);
    Task<BaseResponse<EmployeeDetailResponse>> GetByIdAsync(Guid id);
    Task<BaseResponse<EmployeeDetailResponse>> CreateEmployeeAsync(EmployeeCreateOrUpdateRequest request);
    Task<BaseResponse<EmployeeDetailResponse>> UpdateEmployeeAsync(Guid id, EmployeeCreateOrUpdateRequest request);
    Task<BaseResponse<bool>> DeleteEmployeeAsync(Guid id);
}