using System.Linq.Dynamic.Core;
using System.Text;
using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Responses.EmployeeResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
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

    public async Task<BaseListResponse<EmployeeResponseModel>> GetEmployeesByCompanyIdAsync(int pageNumber, int pageSize,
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
        var mappedEmployee = _mapper.Map<IEnumerable<EmployeeResponseModel>>(employees);
        return BaseListResponse<EmployeeResponseModel>.SuccessResult(
            mappedEmployee.ToList(),
            totalCount,
            pageSize,
            pageNumber,
            "Lấy danh sách nhân viên thành công"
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
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Không tìm thấy nhân viên!");
        if (employee.IsDeleted)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Nhân viên đã bị xóa!");
        var response = _mapper.Map<EmployeeDetailResponse>(employee);
        return BaseResponse<EmployeeDetailResponse>.SuccessResult(response, "Lấy thông tin nhân viên thành công");
    }

    public async Task<BaseResponse<EmployeeDetailResponse>> CreateEmployeeAsync(EmployeeCreateOrUpdateRequest request)
    {
        var validationResult = await _validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
            return BaseResponse<EmployeeDetailResponse>.ErrorResult($"Lỗi xác thực: {errorMessages}");
        }
        
        var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
        var company = await companyRepository.GetQueryable()
            .AsSplitQuery()
            .Include(c => c.Employees)
            .Include(c => c.Orders)
            .ThenInclude(o => o.OrderSubscriptions)
            .ThenInclude(os => os.Subscription)
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId);

        if (company == null)
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Không tìm thấy công ty!");
        }
        
        var activeOrder = company.Orders
            .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.IsDeleted == false)
            .OrderByDescending(o => o.CreatedDate)
            .FirstOrDefault();

        if (activeOrder == null)
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Công ty chưa có gói dịch vụ hoạt động!");
        }
        
        var sub = activeOrder.OrderSubscriptions?.FirstOrDefault()?.Subscription;
        if (sub == null)
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Không tìm thấy thông tin gói dịch vụ!");
        }
        
        if (company.Employees.Count >= sub.MaxEmployees)
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                $"Công ty đã đạt giới hạn {sub.MaxEmployees} nhân viên của gói hiện tại!");
        }

        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var existingEmployee = await employeeRepository.GetQueryable()
            .FirstOrDefaultAsync(e => e.EmployeeEmail == request.EmployeeEmail && !e.IsDeleted);

        if (existingEmployee != null)
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                $"Nhân viên với email '{request.EmployeeEmail}' đã tồn tại.");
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
                $"Tài khoản với email '{request.EmployeeEmail}' đã tồn tại cho một khách hàng.");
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
        var response = _mapper.Map<EmployeeDetailResponse>(employee);

        string successMessage;
        if (emailSent)
        {
            successMessage = "Tạo nhân viên thành công và đã gửi thông tin đăng nhập vào email của họ.";
        }
        else
        {
            successMessage = $"Tạo nhân viên thành công nhưng không gửi được email: {emailErrorMessage}";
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
            return BaseResponse<EmployeeDetailResponse>.ErrorResult($"Lỗi xác thực: {errorMessages}");
        }

        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetById(id);
        if (employee == null || employee.IsDeleted)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                "Không tìm thấy nhân viên hoặc nhân viên đã bị xóa!");
        if (employee.EmployeeEmail != request.EmployeeEmail)
        {
            var existingEmployeeWithEmail = await employeeRepository.GetQueryable()
                .FirstOrDefaultAsync(e => e.EmployeeEmail == request.EmployeeEmail && !e.IsDeleted && e.Id != id);

            if (existingEmployeeWithEmail != null)
            {
                return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                    $"Nhân viên với email '{request.EmployeeEmail}' đã tồn tại.");
            }
        }

        _mapper.Map(request, employee);
        employee.LastUpdatedDate = DateTime.UtcNow;
        employeeRepository.UpdateAsync(employee);
        await _unitOfWork.SaveChangesAsync();
        var response = _mapper.Map<EmployeeDetailResponse>(employee);
        return BaseResponse<EmployeeDetailResponse>.SuccessResult(response, "Cập nhật thông tin nhân viên thành công");
    }

    public async Task<BaseResponse<bool>> DeleteEmployeeAsync(Guid id)
    {
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetQueryable()
            .Include(e => e.EmployeeSchedules)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null || employee.IsDeleted)
            return BaseResponse<bool>.ErrorResult("Không tìm thấy nhân viên hoặc nhân viên đã bị xóa!");
        var today = DateTime.Today;
        if (employee.EmployeeSchedules.Any(schedule => schedule.Timestamp.Date == today))
            return BaseResponse<bool>.ErrorResult("Không thể xóa nhân viên khi đã có lịch trình cho hôm nay!");
        employeeRepository.Delete(employee);
        await _unitOfWork.SaveChangesAsync();
        return BaseResponse<bool>.SuccessResult(true, "Xóa nhân viên thành công");
    }

    public async Task<BaseResponse<EmployeeAccessResponse>> CheckEmployeeAccessAsync(Guid employeeId, Guid gateId, SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums.AccessType accessType)
    {
        try
        {
            // Get employee with their face data
            var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
            var employee = await employeeRepository.GetQueryable()
                .Include(e => e.EmployeeFaces.Where(ef => ef.Status == FaceStatus.Active))
                .Include(e => e.EmployeeSchedules.Where(es => es.IsDeleted == false))
                .FirstOrDefaultAsync(e => e.Id == employeeId && !e.IsDeleted);

            if (employee == null)
            {
                return BaseResponse<EmployeeAccessResponse>.ErrorResult("Không tìm thấy nhân viên hoặc nhân viên đã bị xóa!");
            }

            // Check if employee status is active
            if (employee.Status != EmployeeStatus.ACTIVE)
            {
                var statusAccessLog = await CreateAccessLog(employeeId, gateId, accessType, false, "Nhân viên không hoạt động");
                return BaseResponse<EmployeeAccessResponse>.ErrorResult("Nhân viên không hoạt động",
                    new List<string> { "Employee status is not active" });
            }

            //// Check if the employee has at least one active face
            //if (employee.EmployeeFaces == null || !employee.EmployeeFaces.Any())
            //{
            //    var faceAccessLog = await CreateAccessLog(employeeId, gateId, accessType, false, "Nhân viên chưa có dữ liệu khuôn mặt");
            //    return BaseResponse<EmployeeAccessResponse>.ErrorResult("Nhân viên chưa có dữ liệu khuôn mặt",
            //        new List<string> { "No face data registered" });
            //}

            // Get gate details
            var gateRepository = _unitOfWork.GetRepositoryByEntity<Gate>();
            var gate = await gateRepository.GetById(gateId);
            if (gate == null)
            {
                return BaseResponse<EmployeeAccessResponse>.ErrorResult("Không tìm thấy thông tin cửa!");
            }

            // Check employee schedule for today
            var today = DateTime.Today;
            var currentTime = DateTime.Now.TimeOfDay;

            var todaySchedule = employee.EmployeeSchedules
                .Where(es => es.Timestamp.Date == today && es.IsDeleted == false)
                .OrderBy(es => es.StartTime)
                .FirstOrDefault();

            var hasScheduleToday = todaySchedule != null;
            bool hasAccessPermission = false;
            string accessDeniedReason = "";

            // Create response model
            var accessResponse = new EmployeeAccessResponse
            {
                EmployeeId = employee.Id,
                EmployeeName = employee.EmployeeName,
                EmployeeEmail = employee.EmployeeEmail,
                Status = employee.Status,
                Position = employee.Position,
                HasScheduleToday = hasScheduleToday
            };

            if (hasScheduleToday)
            {
                accessResponse.ScheduleStartTime = today.Add(todaySchedule.StartTime);
                accessResponse.ScheduleEndTime = today.Add(todaySchedule.EndTime);

                // Check if current time is within the schedule time range with a 30 min buffer before start time
                var bufferStartTime = todaySchedule.StartTime.Add(TimeSpan.FromMinutes(-30));

                if (currentTime >= bufferStartTime && currentTime <= todaySchedule.EndTime.Add(TimeSpan.FromMinutes(30)))
                {
                    hasAccessPermission = true;
                }
                else
                {
                    accessDeniedReason = "Nhân viên không trong giờ làm việc";
                }
            }
            else
            {
                accessDeniedReason = "Nhân viên không có lịch làm việc hôm nay";
            }

            // Create access log
            var accessLog = await CreateAccessLog(employeeId, gateId, accessType, hasAccessPermission, accessDeniedReason);

            // Update response
            accessResponse.HasAccessPermission = hasAccessPermission;
            accessResponse.AccessDeniedReason = accessDeniedReason;
            accessResponse.AccessLogId = accessLog?.Id;

            if (hasAccessPermission)
            {
                return BaseResponse<EmployeeAccessResponse>.SuccessResult(accessResponse, "Nhân viên có quyền truy cập cửa");
            }
            else
            {
                return BaseResponse<EmployeeAccessResponse>.ErrorResult(accessDeniedReason, new List<string> { accessDeniedReason });
            }
        }
        catch (Exception ex)
        {
            return BaseResponse<EmployeeAccessResponse>.ErrorResult(
                $"Lỗi kiểm tra quyền truy cập: {ex.Message}",
                new List<string> { ex.ToString() });
        }
    }

    private async Task<AccessLog> CreateAccessLog(Guid employeeId, Guid gateId, AccessType accessType, bool accessGranted, string reason = "")
    {
        try
        {
            var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
            var employee = await employeeRepository.GetQueryable()
                .Include(e => e.EmployeeFaces.Where(ef => ef.Status == FaceStatus.Active))
                .FirstOrDefaultAsync(e => e.Id == employeeId);

            if (employee == null || !employee.EmployeeFaces.Any())
            {
                return null;
            }

            // Get the primary/first face to associate with this access log
            var employeeFace = employee.EmployeeFaces.FirstOrDefault();
            if (employeeFace == null)
            {
                return null;
            }

            var accessLogRepository = _unitOfWork.GetRepositoryByEntity<AccessLog>();
            var accessLog = new AccessLog
            {
                Id = Guid.NewGuid(),
                EmployeeID = employeeId,
                GateID = gateId,
                AccessGranted = accessGranted,
                AccessType = accessType,
                Timestamp = DateTime.UtcNow,
                CreatedDate = DateTime.UtcNow
            };

            await accessLogRepository.AddAsync(accessLog);
            await _unitOfWork.SaveChangesAsync();

            return accessLog;
        }
        catch (Exception)
        {
            // Log the error but continue, as access log creation should not block access decision
            return null;
        }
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