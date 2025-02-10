using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;

namespace BusinessLogicLayer.ServiceContracts;

public interface IEmployeeService
{
    Task<BaseListResponse<EmployeeResponse>> GetEmployeesByCompanyIdAsync(int pageNumber, int pageSize, string sortBy,
        string sortDirection, string searchTerm, Guid companyId);

    Task<EmployeeDetailResponse> GetByIdAsync(Guid id);
    Task<EmployeeDetailResponse> CreateEmployeeAsync(EmployeeCreateOrUpdateRequest request);
    Task<EmployeeDetailResponse> UpdateEmployeeAsync(Guid id, EmployeeCreateOrUpdateRequest request);
    Task DeleteEmployeeAsync(Guid id);
}