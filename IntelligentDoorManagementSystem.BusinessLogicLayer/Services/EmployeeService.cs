using BusinessLogicLayer.ServiceContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using System.Linq.Dynamic.Core;
using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IValidator<EmployeeCreateOrUpdateRequest> _validator;

    public EmployeeService(IUnitOfWork unitOfWork, IMapper mapper, IValidator<EmployeeCreateOrUpdateRequest> validator)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _validator = validator;
    }

    public async Task<BaseListResponse<EmployeeResponse>> GetEmployeesByCompanyIdAsync(int pageNumber, int pageSize, string sortBy,
        string sortDirection, string searchTerm, Guid companyId)
    {
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var query = employeeRepository.GetQueryable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(e => e.EmployeeName.Contains(searchTerm) || e.PhoneNumber.Contains(searchTerm));
        query = query.Where(e => e.Company.Id == companyId && e.IsDeleted == false);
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

    public async Task<EmployeeDetailResponse> GetByIdAsync(Guid id)
    {
        var repository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await repository.GetQueryable()
            .Include(e => e.EmployeeFaces)
            .Include(e => e.AccessLogs)
            .Include(e => e.EmployeeSchedules.Where(es => es.IsDeleted == false))
            .FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null)
            throw new Exception("Employee not found!");
        if (employee.IsDeleted)
            throw new Exception("Employee has been deleted!");
        var response = _mapper.Map<EmployeeDetailResponse>(employee);
        return response;
    }

    public async Task<EmployeeDetailResponse> CreateEmployeeAsync(EmployeeCreateOrUpdateRequest request)
    {
        var validationResult = await _validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(
                ", ",
                validationResult.Errors.Select(e => e.ErrorMessage)
            );
            throw new Exception($"Validation failed: {errorMessages}");
        }
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = _mapper.Map<Employee>(request);
        employee.Id = Guid.NewGuid();
        employee.IsDeleted = false;
        employeeRepository.AddAsync(employee);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<EmployeeDetailResponse>(employee);
    }

    public async Task<EmployeeDetailResponse> UpdateEmployeeAsync(Guid id, EmployeeCreateOrUpdateRequest request)
    {
        var validationResult = await _validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(
                ", ",
                validationResult.Errors.Select(e => e.ErrorMessage)
            );
            throw new Exception($"Validation failed: {errorMessages}");
        }
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetById(id);
        if (employee == null || employee.IsDeleted)
        {
            throw new Exception("Employee not found or has been deleted!");
        }
        _mapper.Map(request, employee);
        employeeRepository.Update(employee);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<EmployeeDetailResponse>(employee);
    }

    public async Task DeleteEmployeeAsync(Guid id)
    {
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetQueryable()
            .Include(e => e.EmployeeSchedules)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null || employee.IsDeleted)
        {
            throw new Exception("Nhân viên không tìm thấy hoặc đã bị xóa!");
        }
        var today = DateTime.Today;
        if (employee.EmployeeSchedules.Any(schedule => schedule.Timestamp.Date == today))
        {
            throw new Exception("Không thể xóa nhân viên khi đang có lịch làm!");
        }
        employeeRepository.Delete(employee);
        await _unitOfWork.SaveChangesAsync();
    }
}