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

    public async Task<UserDetailResponse> GetByIdAsync(Guid id)
    {
        var repository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var user = await repository.GetQueryable()
            .Include(u => u.UserRoles)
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
        var user = await userRepository.GetById(id);
        if (user == null)
            throw new Exception("User not found!");
        var subscriptionRepository = _unitOfWork.GetRepositoryByEntity<Subscription>();
        var processedSubscriptions = new HashSet<Guid>();
        if (user.Orders != null)
        {
            foreach (var order in user.Orders)
            {
                if (order.SubscriptionId.HasValue && !processedSubscriptions.Contains(order.SubscriptionId.Value))
                {
                    var subscription = await subscriptionRepository.GetById(order.SubscriptionId.Value);
                    if (subscription != null)
                    {
                        subscription.IsDeleted = true;
                        await subscriptionRepository.UpdateAsync(subscription);
                        processedSubscriptions.Add(order.SubscriptionId.Value);
                    }
                }
            }
        }
        user.IsDeleted = true;
        await userRepository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }
}