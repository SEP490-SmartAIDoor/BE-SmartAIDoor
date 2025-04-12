using BusinessLogicLayer.Models.Requests.CompanyRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface ICompanyService
        : IBaseService<Company, CompanyResponse, CreateOrUpdateCompanyRequest>
    {
        Task<BaseResponse<List<CompanyResponse>>> GetCompaniesByOrganizationIdAsync(
            Guid organizationId
        );
        Task<BaseResponse<List<CompanyExpiryResponse>>> GetCompanyByOrganizationIdWithExpiryAsync(
            Guid organizationId);
        Task<bool> HasLocationManagerPermission(Guid locationId);
        Task<bool> HasCompanyManagerPermission(Guid companyId);
        Task<Company> GetCompanyByNameAsync(string companyName);
    }
}