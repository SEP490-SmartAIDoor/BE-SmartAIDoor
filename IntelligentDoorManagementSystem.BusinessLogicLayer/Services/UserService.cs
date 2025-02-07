using AutoMapper;
using BusinessLogicLayer.Models.Requests.UserRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using System.Linq.Dynamic.Core;
using FluentValidation;
using FluentValidation.Results;

namespace BusinessLogicLayer.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IValidator<UpdateUserRequest> _updateValidator;

    public UserService(IUnitOfWork unitOfWork, IMapper mapper, IValidator<UpdateUserRequest> updateValidator)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _updateValidator = updateValidator;
    }
    public async Task<BaseListResponse<UserResponse>> GetAllAsync(int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm)
    {
        var userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var query = userRepository.GetQueryable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(u => u.PersonName.Contains(searchTerm) || u.Email.Contains(searchTerm));
        }
        query = query.Where(u => u.IsDeleted == false);
        var totalCount = await query.CountAsync();
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = (sortDirection?.ToLower() == "desc") ? "desc" : "asc";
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

    public async Task DeleteUserRoleAsync(DeleteUserRoleRequest request)
    {
        var roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();
        var role = await roleRepository.GetQueryable().FirstOrDefaultAsync(r => r.RoleName == request.RoleName);
        if (role == null)
        {
            throw new Exception($"Không tìm thấy role với tên: {request.RoleName}");
        }

        var userRoleRepository = _unitOfWork.GetRepositoryByEntity<UserRole>();
        var userRole = await userRoleRepository.GetQueryable()
            .FirstOrDefaultAsync(ur => ur.UserID == request.UserId && ur.RoleID == role.Id);
        if (userRole == null)
        {
            throw new Exception("User không có role này hoặc mapping không tồn tại.");
        }

        userRoleRepository.Delete(userRole);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<UserDetailResponse> GetByIdAsync(Guid id)
    {
        var repository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var user = await repository.GetQueryable()
            .Include(u => u.UserRoles.Where(ur => !ur.IsDeleted))
            .ThenInclude(ur => ur.Role)
            .Include(u => u.Orders)
            .ThenInclude(o => o.Subscription)
            .Include(u => u.Organizations)
            .Include(u => u.SupportTickets)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            throw new Exception("User not found!");
        if (user.IsDeleted == true)
            throw new Exception("User has been deleted!");
        var response = _mapper.Map<UserDetailResponse>(user);
            return response;
    }

    public async Task<bool> UpdateAsync(Guid id, UpdateUserRequest request)
    {
        ValidationResult validationResult = await _updateValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(
                ", ",
                validationResult.Errors.Select(e => e.ErrorMessage)
            );
            throw new Exception($"Validation failed: {errorMessages}");
        }
        var repository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var user = await repository.GetById(id);
        if (user == null)
            throw new Exception("User not found!");
        _mapper.Map(request, user);
        repository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var user = await userRepository.GetQueryable()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Include(u => u.Orders)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            throw new Exception("User not found!");
        if (user.UserRoles != null && user.UserRoles.Any(ur => ur.Role.RoleName == "ADMIN"))
        {
            throw new Exception("Cannot delete an Admin user.");
        }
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
        return true;
    }
}