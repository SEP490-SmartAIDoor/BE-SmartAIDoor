using BusinessLogicLayer.Models.Requests.UserRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

namespace BusinessLogicLayer.ServiceContracts;

public interface IUserService
{
    Task<BaseListResponse<UserResponse>> GetAllAsync(int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm);
    Task<BaseResponse<UserDetailResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BaseResponse<bool>> UpdateAsync(Guid id, UpdateUserRequest request);
    Task<BaseResponse<bool>> DeleteAsync(Guid id);
    Task<BaseResponse<bool>> ChangePasswordAsync(ChangePasswordRequest request);
}