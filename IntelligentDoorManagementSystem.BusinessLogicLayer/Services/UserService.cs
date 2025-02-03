using AutoMapper;
using BusinessLogicLayer.Models.Requests.UserRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using System.Linq.Dynamic.Core;

namespace BusinessLogicLayer.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UserService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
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
        var user = await repository.GetById(id);
        if (user == null)
            throw new Exception("User not found!");
        var response = _mapper.Map<UserDetailResponse>(user);
            return response;
    }

    public async Task<bool> UpdateAsync(Guid id, UpdateUserRequest request)
    {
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
        var repository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var user = await repository.GetById(id);
        if (user == null)
            throw new Exception("User not found!");
        user.IsDeleted = true;
        repository.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }
}