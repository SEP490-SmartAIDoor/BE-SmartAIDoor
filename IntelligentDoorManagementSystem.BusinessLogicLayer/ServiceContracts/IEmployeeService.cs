using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.EmployeeRequest;
using BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.ServiceContracts;

public interface IEmployeeService
{
    Task<BaseListResponse<EmployeeResponseModel>> GetEmployeesByCompanyIdAsync(int pageNumber, int pageSize, string sortBy,
        string sortDirection, string searchTerm, Guid companyId);
    Task<BaseResponse<EmployeeDetailResponse>> GetByIdAsync(Guid id);
    Task<BaseResponse<EmployeeDetailResponse>> CreateEmployeeAsync(EmployeeCreateOrUpdateRequest request);
    Task<BaseResponse<EmployeeDetailResponse>> UpdateEmployeeAsync(Guid id, EmployeeCreateOrUpdateRequest request);
    Task<BaseResponse<bool>> DeleteEmployeeAsync(Guid id);
    Task<BaseResponse<EmployeeAccessResponse>> CheckEmployeeAccessAsync(Guid employeeId, Guid gateId, AccessType accessType);
    Task<BaseResponse<EmployeeImportResponse>> ImportEmployeesFromExcelAsync(EmployeeImportRequest request);
}