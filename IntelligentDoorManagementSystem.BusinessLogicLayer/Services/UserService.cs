using System.Linq.Dynamic.Core;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.UserRequest;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class UserService : IUserService
{
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IValidator<UpdateUserRequest> _updateValidator;

    public UserService(IUnitOfWork unitOfWork, IMapper mapper, IHttpContextAccessor httpContextAccessor,
        IValidator<UpdateUserRequest> updateValidator)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _httpContextAccessor = httpContextAccessor;
        _updateValidator = updateValidator;
    }

    public async Task<BaseListResponse<UserResponse>> GetAllAsync(int pageNumber, int pageSize, string sortBy,
        string sortDirection, string searchTerm)
    {
        var userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var query = userRepository.GetQueryable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(u => u.PersonName.Contains(searchTerm) || u.Email.Contains(searchTerm));
        query = query.Where(u => u.IsDeleted == false);
        query = query.Where(u => u.UserRoles.Count() == 1 && u.UserRoles.Any(ur => ur.Role.RoleName == "CUSTOMER"));
        query = query.OrderByDescending(u => u.CreatedDate);
        var totalCount = await query.CountAsync();
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }

        query = query.Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);
        var users = await query.ToListAsync();
        var mappedUsers = _mapper.Map<IEnumerable<UserResponse>>(users);
        return BaseListResponse<UserResponse>.SuccessResult(
            mappedUsers.ToList(),
            totalCount,
            pageSize,
            pageNumber,
            "Get users successfully"
        );
    }

    public async Task<BaseResponse<UserDetailResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var user = await repository.GetQueryable()
            .AsSplitQuery()
            .Include(u => u.UserRoles.Where(ur => !ur.IsDeleted))
            .ThenInclude(ur => ur.Role)
            .Include(u => u.Orders.Where(o => !o.IsDeleted)) // Lọc Orders không bị xóa
            .ThenInclude(o => o.OrderSubscriptions)
            .ThenInclude(os => os.Subscription)
            .Include(u => u.Orders)
            .ThenInclude(o => o.Payment)
            .Include(u => u.Organizations.Where(o => !o.IsDeleted)) // Lọc Organizations không bị xóa
            .ThenInclude(o => o.Companies.Where(c => !c.IsDeleted)) // Lọc Companies không bị xóa
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted, cancellationToken);

        if (user == null)
            return BaseResponse<UserDetailResponse>.ErrorResult("User not found or has been deleted!");

        var response = _mapper.Map<UserDetailResponse>(user);
        return BaseResponse<UserDetailResponse>.SuccessResult(response, "User retrieved successfully");
    }

    public async Task<BaseResponse<bool>> UpdateAsync(Guid id, UpdateUserRequest request)
    {
        var validationResult = await _updateValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
            return BaseResponse<bool>.ErrorResult($"Validation failed: {errorMessages}");
        }

        var repository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var user = await repository.GetById(id);
        if (user == null)
            return BaseResponse<bool>.ErrorResult("User not found!");

        _mapper.Map(request, user);
        await repository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
        return BaseResponse<bool>.SuccessResult(true, "User updated successfully");
    }

    public async Task<BaseResponse<bool>> DeleteAsync(Guid id)
    {
        var userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var user = await userRepository.GetQueryable()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Include(u => u.Orders)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
            return BaseResponse<bool>.ErrorResult("User not found!");
        if (user.UserRoles != null && user.UserRoles.Any(ur => ur.Role.RoleName == "ADMIN"))
            return BaseResponse<bool>.ErrorResult("Cannot delete an Admin user.");

        var orderRepository = _unitOfWork.GetRepositoryByEntity<Order>();
        if (user.Orders != null)
        {
            foreach (var order in user.Orders)
            {
                order.IsDeleted = true;
                await orderRepository.UpdateAsync(order);
            }

            await _unitOfWork.SaveChangesAsync();
        }

        user.IsDeleted = true;
        await userRepository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
        return BaseResponse<bool>.SuccessResult(true, "User deleted successfully");
    }

    public async Task<BaseResponse<bool>> ChangePasswordAsync(ChangePasswordRequest request)
    {
        try
        {
            var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
            if (string.IsNullOrWhiteSpace(currentUserId))
                return BaseResponse<bool>.ErrorResult("Không xác định được UserId từ token.");

            var userRepo = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
            var user = await userRepo.GetQueryable()
                .FirstOrDefaultAsync(u => u.Id.ToString() == currentUserId);

            if (user == null)
                return BaseResponse<bool>.ErrorResult("User không tồn tại.");

            if (user.IsDeleted)
                return BaseResponse<bool>.ErrorResult("User đã bị xóa.");

            bool isOldPasswordCorrect = BCrypt.Net.BCrypt.Verify(request.OldPassword, user.PasswordHash);
            if (!isOldPasswordCorrect)
                return BaseResponse<bool>.ErrorResult("Mật khẩu cũ không chính xác.");

            if (request.NewPassword != request.ConfirmNewPassword)
                return BaseResponse<bool>.ErrorResult("Mật khẩu mới và xác nhận mật khẩu không khớp.");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            await userRepo.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();

            return BaseResponse<bool>.SuccessResult(true, "Đổi mật khẩu thành công!");
        }
        catch (Exception ex)
        {
            return BaseResponse<bool>.ErrorResult("Đã xảy ra lỗi khi đổi mật khẩu.");
        }
    }
}