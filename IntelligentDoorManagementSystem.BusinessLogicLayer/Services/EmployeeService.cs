using System.Linq.Dynamic.Core;
using System.Text;
using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<EmployeeCreateOrUpdateRequest> _validator;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IEmailService _emailService;

    public EmployeeService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IValidator<EmployeeCreateOrUpdateRequest> validator,
        IHttpContextAccessor httpContextAccessor,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _validator = validator;
        _httpContextAccessor = httpContextAccessor;
        _emailService = emailService;
    }

    public async Task<BaseListResponse<EmployeeResponse>> GetEmployeesByCompanyIdAsync(int pageNumber, int pageSize,
        string sortBy,
        string sortDirection, string searchTerm, Guid companyId)
    {
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var query = employeeRepository.GetQueryable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(e => e.EmployeeName.Contains(searchTerm) || e.PhoneNumber.Contains(searchTerm));
        query = query.Where(e => e.Company.Id == companyId && e.IsDeleted == false);
        query = query.OrderByDescending(e => e.CreatedDate);
        query = query.Include(e => e.EmployeeFaces);
        var totalCount = await query.CountAsync();
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }

        query = query.Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);
        var employees = await query.ToListAsync();
        var mappedEmployee = _mapper.Map<IEnumerable<EmployeeResponse>>(employees);
        return BaseListResponse<EmployeeResponse>.SuccessResult(
            mappedEmployee.ToList(),
            totalCount,
            pageSize,
            pageNumber,
            "Get employees successfully"
        );
    }

    public async Task<BaseResponse<EmployeeDetailResponse>> GetByIdAsync(Guid id)
    {
        var repository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await repository.GetQueryable()
            .Include(e => e.EmployeeFaces)
            .Include(e => e.AccessLogs)
            .Include(e => e.EmployeeSchedules.Where(es => es.IsDeleted == false))
            .FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Employee not found!");
        if (employee.IsDeleted)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Employee has been deleted!");
        var response = _mapper.Map<EmployeeDetailResponse>(employee);
        return BaseResponse<EmployeeDetailResponse>.SuccessResult(response, "Employee retrieved successfully");
    }

    public async Task<BaseResponse<EmployeeDetailResponse>> CreateEmployeeAsync(EmployeeCreateOrUpdateRequest request)
    {
        var validationResult = await _validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
            return BaseResponse<EmployeeDetailResponse>.ErrorResult($"Validation failed: {errorMessages}");
        }

        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var existingEmployee = await employeeRepository.GetQueryable()
            .FirstOrDefaultAsync(e => e.EmployeeEmail == request.EmployeeEmail && !e.IsDeleted);

        if (existingEmployee != null)
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                $"An employee with email '{request.EmployeeEmail}' already exists.");
        }

        var userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();

        var existingUser = await userRepository.GetQueryable()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u =>
                u.Email == request.EmployeeEmail &&
                u.UserRoles.Any(ur => ur.Role.RoleName.ToUpper() == "CUSTOMER"));

        if (existingUser != null)
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                $"An account with email '{request.EmployeeEmail}' already exists for a customer.");
        }

        var employee = _mapper.Map<Employee>(request);
        employee.Id = Guid.NewGuid();
        employee.IsDeleted = false;
        employee.CustomerID = GetCurrentUserId();
        employee.EmployeeLoginCode = GenerateEmployeeLoginCode();
        employee.CreatedDate = DateTime.UtcNow;
        await employeeRepository.AddAsync(employee);

        bool emailSent = false;
        string emailErrorMessage = string.Empty;

        try
        {
            await _emailService.SendEmployeeLoginCodeAsync(
                employee.EmployeeEmail,
                employee.EmployeeName,
                employee.EmployeeLoginCode
            );
            emailSent = true;
        }
        catch (Exception ex)
        {
            emailErrorMessage = ex.Message;
            Console.WriteLine($"Failed to send login email: {ex.Message}");
        }

        var savedSuccessfully = await _unitOfWork.SaveChangesAsync();

        if (!savedSuccessfully)
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Failed to save employee to database.");
        }

        var response = _mapper.Map<EmployeeDetailResponse>(employee);

        string successMessage;
        if (emailSent)
        {
            successMessage = "Employee created successfully and login information sent to their email.";
        }
        else
        {
            successMessage = $"Employee created successfully but failed to send email: {emailErrorMessage}";
        }

        return BaseResponse<EmployeeDetailResponse>.SuccessResult(response, successMessage);
    }

    public async Task<BaseResponse<EmployeeDetailResponse>> UpdateEmployeeAsync(Guid id,
        EmployeeCreateOrUpdateRequest request)
    {
        var validationResult = await _validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
            return BaseResponse<EmployeeDetailResponse>.ErrorResult($"Validation failed: {errorMessages}");
        }

        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetById(id);
        if (employee == null || employee.IsDeleted)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Employee not found or has been deleted!");
        if (employee.EmployeeEmail != request.EmployeeEmail)
        {
            var existingEmployeeWithEmail = await employeeRepository.GetQueryable()
                .FirstOrDefaultAsync(e => e.EmployeeEmail == request.EmployeeEmail && !e.IsDeleted && e.Id != id);

            if (existingEmployeeWithEmail != null)
            {
                return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                    $"An employee with email '{request.EmployeeEmail}' already exists.");
            }
        }

        _mapper.Map(request, employee);
        employee.LastUpdatedDate = DateTime.UtcNow;
        employeeRepository.UpdateAsync(employee);
        await _unitOfWork.SaveChangesAsync();
        var response = _mapper.Map<EmployeeDetailResponse>(employee);
        return BaseResponse<EmployeeDetailResponse>.SuccessResult(response, "Employee updated successfully");
    }

    public async Task<BaseResponse<bool>> DeleteEmployeeAsync(Guid id)
    {
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetQueryable()
            .Include(e => e.EmployeeSchedules)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null || employee.IsDeleted)
            return BaseResponse<bool>.ErrorResult("Employee not found or already deleted!");
        var today = DateTime.Today;
        if (employee.EmployeeSchedules.Any(schedule => schedule.Timestamp.Date == today))
            return BaseResponse<bool>.ErrorResult("Cannot delete employee when there is a schedule for today!");
        employeeRepository.Delete(employee);
        await _unitOfWork.SaveChangesAsync();
        return BaseResponse<bool>.SuccessResult(true, "Employee deleted successfully");
    }

    private string GenerateEmployeeLoginCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        var code = new StringBuilder("E");

        for (int i = 0; i < 9; i++)
        {
            code.Append(chars[random.Next(chars.Length)]);
        }

        return code.ToString();
    }

    private Guid GetCurrentUserId()
    {
        var uidClaim = _httpContextAccessor.HttpContext?.User.Claims
            .FirstOrDefault(c => c.Type == "uid");

        if (uidClaim == null || !Guid.TryParse(uidClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("User not authenticated");
        }

        return userId;
    }
}