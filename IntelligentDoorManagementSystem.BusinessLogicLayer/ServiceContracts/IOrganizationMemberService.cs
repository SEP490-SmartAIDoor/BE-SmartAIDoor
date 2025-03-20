using BusinessLogicLayer.Models.Requests.OrganizationMemberRequest;
using BusinessLogicLayer.Models.Responses.OrganzationMemberResponse;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface IOrganizationMemberService
    {
        Task<BaseResponse<List<OrganizationMemberResponse>>> GetAllByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default);

        Task<BaseResponse<OrganizationMemberResponse>> GetByIdAsync(Guid id);

        Task<BaseListResponse<OrganizationMemberResponse>> GetPagedListByOrganizationIdAsync(
            Guid organizationId,
            string searchTerm = null,
            string orderBy = null,
            int pageIndex = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default);

        Task<BaseResponse<OrganizationMemberResponse>> AddMemberAsync(CreateOrganizationMemberRequest request);

        Task<BaseResponse<OrganizationMemberResponse>> UpdateMemberAsync(Guid id, UpdateOrganizationMemberRequest request);

        Task<BaseResponse<bool>> RemoveMemberAsync(Guid id);

        Task<BaseResponse<bool>> RemoveMembersAsync(List<Guid> ids);

        Task<bool> HasLocationManagerPermission(Guid locationId);

        Task<bool> HasCompanyManagerPermission(Guid companyId);
    }
}
