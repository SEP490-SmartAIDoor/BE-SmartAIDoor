using BusinessLogicLayer.Models.Requests.UserRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

namespace BusinessLogicLayer.ServiceContracts;

public interface IUserService
{
    Task<BaseListResponse<UserResponse>> GetAllAsync(int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm);
    Task DeleteUserRoleAsync(DeleteUserRoleRequest request);
    Task<UserDetailResponse> GetByIdAsync(Guid id);
    Task<bool> UpdateAsync(Guid id, UpdateUserRequest request);
    Task<bool> DeleteAsync(Guid id);
}