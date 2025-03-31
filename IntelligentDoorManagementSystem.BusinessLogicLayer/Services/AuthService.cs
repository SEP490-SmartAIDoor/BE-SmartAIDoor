using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AutoMapper;
using BusinessLogicLayer.Models.Responses.AuthenticationResponse;
using DataAccessLayer.Enums;
using FluentValidation;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using StackExchange.Redis;
using Role = SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Role;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class AuthService : IAuthService
{
    private readonly IConfiguration _configuration;
    private readonly IEmailService _emailService;
    private readonly IConfigurationSection _googleSettings;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IMapper _mapper;
    private readonly IConnectionMultiplexer _redis;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<EmployeeLoginRequest> _employeeLoginRequest;
    private readonly IValidator<SetPasswordRequest> _setPasswordValidator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UpdateRoleRequest> _updateRoleValidator;
    private readonly IValidator<SetForgotPasswordRequest> _setForgotPasswordValidator;

    public AuthService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IConfiguration configuration,
        IValidator<LoginRequest> loginValidator,
        IValidator<UpdateRoleRequest> updateRoleValidator,
        IValidator<SetPasswordRequest> setPasswordValidator,
        IConnectionMultiplexer redis,
        IEmailService emailService,
        IValidator<RegisterRequest> registerValidator,
        IValidator<EmployeeLoginRequest> employeeLoginRequest,
        IValidator<SetForgotPasswordRequest> setForgotPasswordValidator
    )
    {
        _loginValidator = loginValidator;
        _updateRoleValidator = updateRoleValidator;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _configuration = configuration;
        _redis = redis;
        _emailService = emailService;
        _registerValidator = registerValidator;
        _setPasswordValidator = setPasswordValidator;
        _employeeLoginRequest = employeeLoginRequest;
        _setForgotPasswordValidator = setForgotPasswordValidator;
        _googleSettings = _configuration.GetSection("GoogleAuthSettings:Google");
    }

    public async Task<SeedRolesResponse> SeedRolesAsync()
    {
        var roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();

        // Check if roles already exist
        var existingRoles = await roleRepository.GetAll();
        var roleNames = existingRoles.Select(r => r.RoleName).ToList();

        if (
            roleNames.Contains("ADMIN")
            && roleNames.Contains("EMPLOYEE")
            && roleNames.Contains("MANAGER")
            && roleNames.Contains("CUSTOMER")
        )
            return new SeedRolesResponse
            {
                IsSucceed = true,
                Token = "Roles seeding is already done"
            };

        // Create roles if they don't exist
        var roles = new List<Role>
        {
            new() { Id = Guid.NewGuid(), RoleName = "ADMIN" },
            new() { Id = Guid.NewGuid(), RoleName = "EMPLOYEE" },
            new() { Id = Guid.NewGuid(), RoleName = "MANAGER" },
            new() { Id = Guid.NewGuid(), RoleName = "CUSTOMER" }
        };

        foreach (var role in roles)
            if (!roleNames.Contains(role.RoleName))
                await roleRepository.AddAsync(role);

        await _unitOfWork.SaveChangesAsync();

        return new SeedRolesResponse { IsSucceed = true, Token = "Role seeding done successfully" };
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest model)
    {
        // Check for null parameter
        if (model == null)
            throw new ArgumentNullException(nameof(model));

        // Validate RegisterRequest using FluentValidations
        var registerRequestValidationResult = await _registerValidator.ValidateAsync(
            model
        );
        if (!registerRequestValidationResult.IsValid)
        {
            var errors = string.Join(
                ", ",
                registerRequestValidationResult.Errors.Select(temp => temp.ErrorMessage)
            );
            throw new ArgumentException(errors);
        }

        // Kiểm tra xem người dùng đã tồn tại chưa
        var existingUser = await _unitOfWork
            .GetRepository<IUserRepository>()
            .GetUserByEmailAsync(model.Email);
        if (existingUser != null)
            throw new Exception("User already exists.");

        // Tạo OTP
        var otp = GenerateOtp();
        var otpExpiration = TimeSpan.FromMinutes(
            double.Parse(_configuration["SMTP:expiryInMinutes"])
        );

        // Lưu OTP vào Redis
        var redisDb = _redis.GetDatabase();
        await redisDb.StringSetAsync($"OTP:{model.Email}", otp, otpExpiration);

        // Tạo người dùng mới
        var user = _mapper.Map<ApplicationUser>(model);
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);

        await _unitOfWork.GetRepositoryByEntity<ApplicationUser>().AddAsync(user);
        await _unitOfWork.SaveChangesAsync(); // Lưu để lấy ID người dùng

        // Lấy vai trò "Customer"
        var roleRepository = _unitOfWork.GetRepository<IRoleRepository>();
        var customerRole = await roleRepository.GetRoleByNameAsync("Customer");
        if (customerRole == null)
            throw new Exception("Role 'CUSTOMER' not found.");

        // Gán vai trò "Customer" cho người dùng
        var userRoleRepository = _unitOfWork.GetRepository<IUserRoleRepository>();
        var userRole = new UserRole
        {
            Id = user.Id,
            RoleID = customerRole.Id,
            UserID = user.Id
        };
        await userRoleRepository.AddAsync(userRole);

        // Gửi mail OTP song song
        var sendOtpEmailTask = _emailService.SendRegisterOtpAsync(
            model.Email,
            otp,
            int.Parse(_configuration["SMTP:expiryInMinutes"])
        );

        await Task.WhenAll(sendOtpEmailTask, _unitOfWork.SaveChangesAsync());

        return new RegisterResponse
        {
            Message = "User registered successfully. OTP sent to your email.",
            Email = model.Email
        };
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest loginRequest)
    {
        // Check for null parameter
        if (loginRequest == null)
            throw new ArgumentNullException(nameof(loginRequest));

        // Validate LoginRequest using FluentValidations
        var loginRequestValidationResult = await _loginValidator.ValidateAsync(
            loginRequest
        );
        if (!loginRequestValidationResult.IsValid)
        {
            var errors = string.Join(
                ", ",
                loginRequestValidationResult.Errors.Select(temp => temp.ErrorMessage)
            );
            throw new ArgumentException(errors);
        }

        // Check if the email belongs to an employee
        var isEmployee = await _unitOfWork.GetRepositoryByEntity<Employee>()
            .GetQueryable()
            .AnyAsync(e => e.EmployeeEmail == loginRequest.Email);

        if (isEmployee)
        {
            return new LoginResponse
            {
                IsSucceed = false,
                Message = "Employee accounts can only login through the mobile application"
            };
        }

        var user = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>()
            .GetQueryable()
            .Where((u => u.IsDeleted == false))
            .SingleOrDefaultAsync(u => u.Email == loginRequest.Email);

        if (user == null)
            return new LoginResponse
            {
                IsSucceed = false,
                Message = "Account does not exist. Please register an account!"
            };

        if (!BCrypt.Net.BCrypt.Verify(loginRequest.Password, user.PasswordHash))
            return new LoginResponse
            {
                IsSucceed = false,
                Message = "Invalid credentials, please check your email or password!"
            };

        if (!user.IsActive) return new LoginResponse { IsSucceed = false, Message = "Account not verified!" };

        var userRoles = await _unitOfWork.GetRepositoryByEntity<UserRole>()
            .GetQueryable()
            .Include(ur => ur.Role)
            .Where(ur => ur.UserID == user.Id && !ur.IsDeleted)
            .ToListAsync();

        // Generate JWT token
        var tokenResponse = await GenerateJwtToken(user, userRoles, LoginType.Web);
        var refreshToken = GenerateRefreshToken();
        var roleName = userRoles.FirstOrDefault()?.Role?.RoleName ?? "CUSTOMER";

        // Store refresh token to Redis Cache
        var expiryDate = DateTime.UtcNow.AddDays(1); // Thời gian hết hạn refresh token
        await SaveRefreshTokenToRedis(user.Id.ToString(), refreshToken, expiryDate);

        await _unitOfWork.SaveChangesAsync();

        return new LoginResponse
        {
            IsSucceed = true,
            Token = tokenResponse.Token,
            RefreshToken = refreshToken,
            Expiration = tokenResponse.Expiration,
            Role = roleName,
            UserId = user.Id,
            Email = user.Email,
            Message = "Login successfully!"
        };
    }

    public async Task<EmployeeLoginResponse> EmployeeLoginAsync(EmployeeLoginRequest request)
    {
        if (request == null)
        {
            return new EmployeeLoginResponse
            {
                IsSucceed = false,
                Message = "Invalid request"
            };
        }

        var employeeLoginRequestValidationResult = await _employeeLoginRequest.ValidateAsync(request);
        if (!employeeLoginRequestValidationResult.IsValid)
        {
            var errors = string.Join(", ",
                employeeLoginRequestValidationResult.Errors.Select(temp => temp.ErrorMessage));
            throw new ArgumentException(errors);
        }

        var employee = await _unitOfWork.GetRepositoryByEntity<Employee>()
            .GetQueryable()
            .Where(e => e.IsDeleted == false)
            .Include(e => e.Customer)
            .Include(e => e.Company)
            .FirstOrDefaultAsync(e =>
                e.EmployeeEmail == request.Email &&
                e.EmployeeLoginCode == request.Code);

        if (employee == null)
        {
            return new EmployeeLoginResponse
            {
                IsSucceed = false,
                Message = "Invalid employee credentials"
            };
        }

        if (employee.Status != EmployeeStatus.ACTIVE)
        {
            return new EmployeeLoginResponse
            {
                IsSucceed = false,
                Message = "Employee account is not active"
            };
        }

        const string employeeRoleName = "EMPLOYEE";

        var additionalClaims = new List<Claim>
        {
            new Claim("empId", employee.Id.ToString()),
            new Claim(ClaimTypes.Role, employeeRoleName)
        };

        var employeeRole = await _unitOfWork.GetRepositoryByEntity<Role>()
            .GetQueryable()
            .FirstOrDefaultAsync(r => r.RoleName == employeeRoleName);

        if (employeeRole == null)
        {
            return new EmployeeLoginResponse
            {
                IsSucceed = false,
                Message = "EMPLOYEE role not found"
            };
        }

        var userRoles = new List<UserRole>
        {
            new UserRole
            {
                UserID = employee.Id,
                RoleID = employeeRole.Id,
                Role = employeeRole
            }
        };

        var employeeUserForToken = new ApplicationUser
        {
            Id = employee.Id,
            Email = employee.EmployeeEmail,
            PersonName = employee.EmployeeName
        };

        var tokenResponse = await GenerateJwtToken(
            employeeUserForToken,
            userRoles,
            LoginType.Mobile,
            additionalClaims
        );

        var refreshToken = GenerateRefreshToken();
        // Sử dụng employee.Id làm key để lưu refresh token
        await SaveRefreshTokenToRedis(employee.Id.ToString(), refreshToken, DateTime.UtcNow.AddDays(1));

        return new EmployeeLoginResponse
        {
            IsSucceed = true,
            Token = tokenResponse.Token,
            RefreshToken = refreshToken,
            EmployeeID = employee.Id,
            Expiration = tokenResponse.Expiration,
            Email = employee.EmployeeEmail,
            EmployeeName = employee.EmployeeName,
            Role = employeeRoleName,
            Message = "Login successfully"
        };
    }

    public async Task<UpdateRoleResponse> UpdateUserRole(UpdateRoleRequest updateRoleRequest)
    {
        try
        {
            // Check for null parameter
            if (updateRoleRequest == null)
                throw new ArgumentNullException(nameof(updateRoleRequest));

            // Validate UpdateUserRoleRequest using FluentValidations
            var updateUserRoleRequestValidationResult =
                await _updateRoleValidator.ValidateAsync(updateRoleRequest);
            if (!updateUserRoleRequestValidationResult.IsValid)
            {
                var errors = string.Join(
                    ", ",
                    updateUserRoleRequestValidationResult.Errors.Select(temp => temp.ErrorMessage)
                );
                throw new ArgumentException(errors);
            }

            var userRoleRepository = _unitOfWork.GetRepositoryByEntity<UserRole>();
            var roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();

            var newRole = await roleRepository
                .GetQueryable()
                .SingleOrDefaultAsync(r => r.RoleName == updateRoleRequest.RoleName);

            if (newRole == null) return new UpdateRoleResponse { IsSucceed = false, Message = "Role not found!" };

            var currentUserRole = await userRoleRepository
                .GetQueryable()
                .Include(ur => ur.Role)
                .Where(ur => ur.UserID == updateRoleRequest.UserID && !ur.IsDeleted)
                .FirstOrDefaultAsync();

            if (currentUserRole != null)
            {
                if (currentUserRole.Role.RoleName == "ADMIN")
                {
                    if (newRole.RoleName != "ADMIN")
                        return new UpdateRoleResponse
                        {
                            IsSucceed = false,
                            Message = "Cannot downgrade ADMIN role"
                        };
                }
                else if (
                    currentUserRole.Role.RoleName == "MANAGER"
                    || currentUserRole.Role.RoleName == "EMPLOYEE"
                )
                {
                    if (newRole.RoleName == "ADMIN")
                        return new UpdateRoleResponse
                        {
                            IsSucceed = false,
                            Message = "Cannot upgrade MANAGER or EMPLOYEE to ADMIN"
                        };
                }

                await userRoleRepository.DeleteAsync(currentUserRole.Id);
            }

            // Add new role
            var newUserRole = new UserRole
            {
                Id = updateRoleRequest.UserID,
                UserID = updateRoleRequest.UserID,
                RoleID = newRole.Id
            };

            await userRoleRepository.AddAsync(newUserRole);
            await _unitOfWork.SaveChangesAsync();

            return new UpdateRoleResponse
            {
                IsSucceed = true,
                Message = $"Role updated to {updateRoleRequest.RoleName} successfully"
            };
        }
        catch (Exception ex)
        {
            return new UpdateRoleResponse
            {
                IsSucceed = false,
                Message = $"Error while updating role: {ex.Message}"
            };
        }
    }

    public async Task<bool> VerifyOtpAsync(string email, string otp)
    {
        var redisDb = _redis.GetDatabase();

        // Lấy OTP từ Redis
        var storedOtp = await redisDb.StringGetAsync($"OTP:{email}");
        if (storedOtp.IsNullOrEmpty)
            return false; // OTP không tồn tại hoặc đã hết hạn

        // So sánh OTP
        if (storedOtp != otp)
            return false;

        // Xóa OTP sau khi xác minh thành công
        await redisDb.KeyDeleteAsync($"OTP:{email}");

        // Cập nhật IsActive của người dùng thành true
        var userRepository = _unitOfWork.GetRepository<IUserRepository>();
        var user = await userRepository.GetUserByEmailAsync(email);
        if (user == null)
            throw new Exception("User not found.");

        user.IsActive = true;
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest refresh)
    {
        if (string.IsNullOrEmpty(refresh.AccessToken) || string.IsNullOrEmpty(refresh.RefreshToken))
            throw new SecurityTokenException("Invalid token request.");

        ClaimsPrincipal principal;
        try
        {
            principal = GetPrincipalFromExpiredToken(refresh.AccessToken);
        }
        catch (Exception ex)
        {
            throw new SecurityTokenException("Invalid access token.", ex);
        }

        var userIdClaim = principal.FindFirst("uid");
        var userId = userIdClaim?.Value;
        if (string.IsNullOrEmpty(userId))
            throw new SecurityTokenException("Invalid access token claims.");

        // Check refresh token in Redis
        var storedToken = await GetRefreshTokenFromRedis(userId);
        if (storedToken == null
            || storedToken.Value.Token != refresh.RefreshToken
            || storedToken.Value.ExpiryDate < DateTime.UtcNow)
        {
            throw new SecurityTokenException("Invalid or expired refresh token.");
        }

        // Delete old refresh token
        await RemoveRefreshTokenFromRedis(userId);

        // Lấy các claims quan trọng từ token cũ
        var loginTypeClaim = principal.FindFirst("t");
        var employeeIdClaim = principal.FindFirst("empId") ?? principal.FindFirst("ei");
        var roleClaim = principal.FindFirst("r");

        var loginType = loginTypeClaim != null &&
                        Enum.TryParse<LoginType>(loginTypeClaim.Value, out var type)
            ? type
            : LoginType.Web;

        // Chuẩn bị additional claims từ token cũ
        var additionalClaims = new List<Claim>();
        if (employeeIdClaim != null)
        {
            additionalClaims.Add(new Claim("empId", employeeIdClaim.Value));
        }

        // Dùng repository khác nhau tùy theo loginType
        ApplicationUser userForToken = null;
        List<UserRole> userRoles = new List<UserRole>();

        if (loginType == LoginType.Mobile)
        {
            Console.WriteLine($"Refreshing mobile token for userId: {userId}");

            // Truy vấn Employee repository
            var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
            var employee = await employeeRepository.GetQueryable()
                .SingleOrDefaultAsync(e => e.Id.ToString() == userId);

            if (employee == null)
            {
                Console.WriteLine($"Employee not found for ID: {userId}");
                throw new SecurityTokenException("Employee not found.");
            }

            Console.WriteLine($"Found employee: {employee.EmployeeName}, Email: {employee.EmployeeEmail}");

            // Map Employee sang ApplicationUser (chỉ lấy các thông tin cần thiết để tạo token)
            userForToken = new ApplicationUser
            {
                Id = employee.Id,
                Email = employee.EmployeeEmail,
                PersonName = employee.EmployeeName
            };

            // Tìm role EMPLOYEE
            var roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();
            var employeeRole = await roleRepository.GetQueryable()
                .FirstOrDefaultAsync(r => r.RoleName == "EMPLOYEE");

            if (employeeRole == null)
            {
                Console.WriteLine("EMPLOYEE role not found in database");
                throw new SecurityTokenException("EMPLOYEE role not found.");
            }

            // Tạo UserRole cho employee
            userRoles = new List<UserRole>
            {
                new UserRole
                {
                    UserID = employee.Id,
                    RoleID = employeeRole.Id,
                    Role = employeeRole
                }
            };

            // Thêm claim role EMPLOYEE
            additionalClaims.Add(new Claim(ClaimTypes.Role, "EMPLOYEE"));
        }
        else
        {
            // Dành cho web login: truy vấn ApplicationUser như cũ
            var userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
            userForToken = await userRepository.GetQueryable()
                .SingleOrDefaultAsync(u => u.Id.ToString() == userId);
            if (userForToken == null)
                throw new SecurityTokenException("User not found.");

            // Nếu loginType là Web, đảm bảo rằng user không phải là Employee
            var isEmployee = await _unitOfWork.GetRepositoryByEntity<Employee>()
                .GetQueryable()
                .AnyAsync(e => e.EmployeeEmail == userForToken.Email);
            if (isEmployee)
                throw new SecurityTokenException("Employee accounts cannot use web tokens.");

            // Lấy roles từ repository (sử dụng userForToken.Id)
            var userRoleRepository = _unitOfWork.GetRepositoryByEntity<UserRole>();
            userRoles = await userRoleRepository.GetQueryable()
                .Include(ur => ur.Role)
                .Where(ur => ur.UserID.ToString() == userForToken.Id.ToString() && !ur.IsDeleted)
                .ToListAsync();
        }

        // Sinh token mới với các additional claims (nếu có)
        var newAccessTokenResponse = await GenerateJwtToken(userForToken, userRoles, loginType, additionalClaims);
        var newRefreshToken = GenerateRefreshToken();

        // Log token mới để debug
        var jwtTokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = jwtTokenHandler.ReadToken(newAccessTokenResponse.Token) as JwtSecurityToken;
        Console.WriteLine(
            $"New token claims: {JsonSerializer.Serialize(jwtToken.Claims.Select(c => new { type = c.Type, value = c.Value }))}");

        // Lưu refresh token mới vào Redis với key là userForToken.Id
        await SaveRefreshTokenToRedis(userForToken.Id.ToString(), newRefreshToken,
            DateTime.UtcNow.AddDays(loginType == LoginType.Mobile ? 30 : 30));

        var roleName = userRoles.FirstOrDefault()?.Role?.RoleName ?? "CUSTOMER";

        return new LoginResponse
        {
            IsSucceed = true,
            Token = newAccessTokenResponse.Token,
            RefreshToken = newRefreshToken,
            Role = roleName,
            UserId = userForToken.Id,
            Expiration = newAccessTokenResponse.Expiration
        };
    }

    public async Task<ExternalAuthResponse> HandleExternalLogin(ExternalAuthRequest externalAuth)
    {
        try
        {
            // Xác thực token của Google
            var payLoad = await VerifyGoogleToken(externalAuth);
            if (payLoad == null)
                return new ExternalAuthResponse
                {
                    IsSucceed = false,
                    ErrorMessage = "Invalid External Authentication"
                };

            // Kiểm tra xem người dùng đã tồn tại chưa
            var user = await _unitOfWork
                .GetRepositoryByEntity<ApplicationUser>()
                .GetQueryable()
                .FirstOrDefaultAsync(u => u.Email == payLoad.Email);

            // Nếu người dùng chưa tồn tại, tạo mới
            if (user == null)
            {
                user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    PersonName = payLoad.Name,
                    Email = payLoad.Email,
                    IsActive = true,
                    CreatedDate = DateTime.Now,
                    Code = GenerateCode(),
                    PasswordHash = "", // Chưa có mật khẩu
                    CreatedBy = payLoad.Name
                };

                await _unitOfWork.GetRepositoryByEntity<ApplicationUser>().AddAsync(user);
                await _unitOfWork.SaveChangesAsync();

                // Gán vai trò "CUSTOMER" cho người dùng mới nếu chưa có
                var existingClaims = await _unitOfWork
                    .GetRepositoryByEntity<UserRole>()
                    .GetQueryable()
                    .Where(ur => ur.UserID == user.Id)
                    .ToListAsync();

                if (!existingClaims.Any())
                {
                    var customerRoleId = await _unitOfWork
                        .GetRepositoryByEntity<Role>()
                        .GetQueryable()
                        .Where(r => r.RoleName.ToUpper() == "CUSTOMER")
                        .Select(r => r.Id)
                        .FirstOrDefaultAsync();

                    var userRole = new UserRole
                    {
                        UserID = user.Id,
                        RoleID = customerRoleId,
                        CreatedDate = DateTime.Now,
                        CreatedBy = payLoad.Name,
                        Code = GenerateCode()
                    };
                    await _unitOfWork.GetRepositoryByEntity<UserRole>().AddAsync(userRole);
                    await _unitOfWork.SaveChangesAsync();
                }

                // Tạo token cho người dùng mới
                var userRoles = await _unitOfWork
                    .GetRepositoryByEntity<UserRole>()
                    .GetQueryable()
                    .Where(ur => ur.UserID == user.Id)
                    .Include(ur => ur.Role)
                    .ToListAsync();
                var jwtTokenResponse = await GenerateJwtToken(user, userRoles, LoginType.Web);

                // Tạo và lưu refresh token vào Redis (ví dụ: hiệu lực 30 ngày)
                var refreshToken = GenerateRefreshToken();
                await SaveRefreshTokenToRedis(user.Id.ToString(), refreshToken, DateTime.UtcNow.AddDays(30));

                return new ExternalAuthResponse
                {
                    IsSucceed = true,
                    Role = "CUSTOMER",
                    UserId = user.Id.ToString(),
                    Email = user.Email,
                    RequiresPasswordSetup = true,
                    Token = jwtTokenResponse.Token,
                    RefreshToken = refreshToken
                };
            }

            // Nếu người dùng đã tồn tại, lấy các vai trò của user
            var logins = await _unitOfWork
                .GetRepositoryByEntity<UserRole>()
                .GetQueryable()
                .Where(ur => ur.UserID == user.Id)
                .Include(ur => ur.Role)
                .ToListAsync();

            // Xác định vai trò ưu tiên
            string[] rolePriority = { "ADMIN", "MANAGER", "TECHNICALSTAFF", "CUSTOMER" };
            var userRolesList = logins.Select(ur => ur.Role.RoleName.ToUpper()).ToList();
            var selectedRole = "CUSTOMER";
            foreach (var role in rolePriority)
                if (userRolesList.Contains(role))
                {
                    selectedRole = role;
                    break;
                }

            var prioritizedLogins =
                logins.OrderBy(ur => Array.IndexOf(rolePriority, ur.Role.RoleName.ToUpper())).ToList();
            var jwtResponse = await GenerateJwtToken(user, prioritizedLogins, LoginType.Web);

            // Nếu mật khẩu chưa được thiết lập (PasswordHash rỗng)
            if (string.IsNullOrEmpty(user.PasswordHash))
            {
                var jwtForPasswordSetup = await GenerateJwtToken(user, prioritizedLogins, LoginType.Web);
                var refreshToken = GenerateRefreshToken();
                await SaveRefreshTokenToRedis(user.Id.ToString(), refreshToken, DateTime.UtcNow.AddDays(30));

                return new ExternalAuthResponse
                {
                    Token = jwtForPasswordSetup.Token,
                    IsSucceed = true,
                    Role = selectedRole,
                    UserId = user.Id.ToString(),
                    Email = user.Email,
                    RequiresPasswordSetup = true,
                    RefreshToken = refreshToken
                };
            }

            // Người dùng đã có mật khẩu, đăng nhập bình thường
            var normalRefreshToken = GenerateRefreshToken();
            await SaveRefreshTokenToRedis(user.Id.ToString(), normalRefreshToken, DateTime.UtcNow.AddDays(30));

            return new ExternalAuthResponse
            {
                Token = jwtResponse.Token,
                IsSucceed = true,
                Role = selectedRole,
                UserId = user.Id.ToString(),
                Email = user.Email,
                RequiresPasswordSetup = false,
                RefreshToken = normalRefreshToken
            };
        }
        catch (Exception ex)
        {
            return new ExternalAuthResponse
            {
                IsSucceed = false,
                ErrorMessage = ex.Message,
                Token = null,
                RefreshToken = null,
                Email = null,
                Role = null,
                RequiresPasswordSetup = false
            };
        }
    }

    public async Task SetPasswordAsync(SetPasswordRequest request)
    {
        var validationResult = await _setPasswordValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(
                ", ",
                validationResult.Errors.Select(e => e.ErrorMessage)
            );
            throw new Exception($"Validation failed: {errorMessages}");
        }

        var user = await _unitOfWork
            .UserRepository.GetQueryable()
            .FirstOrDefaultAsync(u => u.Email == request.Email);
        if (user == null) throw new Exception("User not found.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<GoogleJsonWebSignature.Payload> VerifyGoogleToken(
        ExternalAuthRequest externalAuth
    )
    {
        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new List<string> { _googleSettings.GetSection("ClientId").Value }
            };
            var payLoad = await GoogleJsonWebSignature.ValidateAsync(
                externalAuth.IdToken,
                settings
            );
            return payLoad;
        }
        catch (Exception e)
        {
            throw new Exception($"Invalid Google token: {e.Message}");
        }
    }

    public async Task<ForgotPasswordResponse> ForgotPasswordAsync(string email)
    {
        var user = await GetUserByEmailOrThrow(email);

        var otp = GenerateOtp();
        await StoreOtpInRedis(email, otp);

        await _emailService.SendForgotPasswordCodeAsync(
            email,
            otp,
            int.Parse(_configuration["SMTP:expiryInMinutes"])
        );

        return new ForgotPasswordResponse
        {
            Message = "Mã OTP đã được gửi tới email của bạn. Vui lòng kiểm tra email để xác nhận và đặt lại mật khẩu."
        };
    }

    public async Task<VerifyOtpResponse> VerifyForgotPasswordOtpAsync(VerifyOtpRequest request)
    {
        await ValidateOtp(request.Email, request.Otp);

        return new VerifyOtpResponse
        {
            Message = "Mã OTP hợp lệ. Bạn có thể thiết lập mật khẩu mới."
        };
    }

    public async Task ResetPasswordAsync(SetForgotPasswordRequest request)
    {
        await ValidateOtp(request.Email, request.OTP);

        if (request.NewPassword != request.ConfirmPassword)
            throw new Exception("Mật khẩu mới và xác nhận mật khẩu không khớp.");

        var user = await GetUserByEmailOrThrow(request.Email);

        var redisDb = _redis.GetDatabase();
        await redisDb.KeyDeleteAsync($"OTP:{request.Email}");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await _unitOfWork.SaveChangesAsync();
    }

    #region Helper Method

    private async Task<ApplicationUser> GetUserByEmailOrThrow(string email)
    {
        var user = await _unitOfWork.UserRepository.GetQueryable().FirstOrDefaultAsync(u => u.Email == email);
        if (user == null)
            throw new Exception("Không tìm thấy người dùng với email này.");

        return user;
    }

    private async Task StoreOtpInRedis(string email, string otp)
    {
        var otpExpiration = TimeSpan.FromMinutes(double.Parse(_configuration["SMTP:expiryInMinutes"]));
        var redisDb = _redis.GetDatabase();
        await redisDb.StringSetAsync($"OTP:{email}", otp, otpExpiration);
    }

    private async Task ValidateOtp(string email, string otp)
    {
        var redisDb = _redis.GetDatabase();
        var storedOtp = await redisDb.StringGetAsync($"OTP:{email}");

        if (storedOtp.IsNullOrEmpty)
            throw new Exception("Mã OTP không tồn tại hoặc đã hết hạn.");

        if (storedOtp != otp)
            throw new Exception("Mã OTP không hợp lệ.");
    }

    private static string GenerateCode()
    {
        var random = new Random();
        var number = random.Next(100, 1000);
        return $"US{number}";
    }

    private async Task<LoginResponse> GenerateJwtToken(
        ApplicationUser user,
        IEnumerable<UserRole> userRoles,
        LoginType loginType,
        IEnumerable<Claim> additionalClaims = null
    )
    {
        var settings = loginType == LoginType.Web
            ? _configuration.GetSection("JWT")
            : _configuration.GetSection("Mobile");

        var key = Encoding.UTF8.GetBytes(settings["SecretKey"]);
        bool isEmployeeLogin = loginType == LoginType.Mobile &&
                               additionalClaims?.Any(c => c.Type == ClaimTypes.Role && c.Value == "EMPLOYEE") == true;

        if (isEmployeeLogin)
        {
            var empIdClaim = additionalClaims.FirstOrDefault(c => c.Type == "empId");
            var empId = empIdClaim?.Value ?? "";

            var claims = new List<Claim>
            {
                new("uid", user.Id.ToString()),
                new("empId", empId),
                new("r", "EMPLOYEE"),
                new("t", loginType.ToString())
            };

            var token = new JwtSecurityToken(
                settings["ValidIssuer"],
                settings["ValidAudience"],
                claims,
                expires: DateTime.UtcNow.AddMinutes(double.Parse(settings["ExpiryMinutes"])),
                signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256
                )
            );

            return new LoginResponse
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                Expiration = token.ValidTo
            };
        }

        string roleName = userRoles.FirstOrDefault()?.Role?.RoleName ?? "CUSTOMER";

        var regularClaims = new List<Claim>
        {
            new("uid", user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new("r", roleName),
            new("t", loginType.ToString())
        };

        if (additionalClaims != null)
        {
            var optimizedClaims = additionalClaims.Select(c => new Claim(
                c.Type switch
                {
                    "empId" => "ei",
                    ClaimTypes.Role => "r",
                    _ => c.Type
                },
                c.Value
            ));
            regularClaims.AddRange(optimizedClaims);
        }

        var regularToken = new JwtSecurityToken(
            settings["ValidIssuer"],
            settings["ValidAudience"],
            regularClaims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(settings["ExpiryMinutes"])),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256
            )
        );

        return new LoginResponse
        {
            Token = new JwtSecurityTokenHandler().WriteToken(regularToken),
            Expiration = regularToken.ValidTo
        };
    }

    private string GenerateOtp()
    {
        var random = new Random();
        return random.Next(100000, 999999).ToString(); // Tạo OTP 6 chữ số
    }

    // Generates a secure random refresh token
    private string GenerateRefreshToken()
    {
        // Generates a 64-byte refresh token as a base64-encoded string
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    private ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        var jsonToken = handler.ReadToken(token) as JwtSecurityToken;
        var loginTypeClaim = jsonToken?.Claims.FirstOrDefault(x => x.Type == "t")?.Value;
        var loginType = loginTypeClaim != null &&
                        Enum.TryParse<LoginType>(loginTypeClaim, out var type)
            ? type
            : LoginType.Web;

        // Chọn settings phù hợp
        var settings = loginType == LoginType.Web
            ? _configuration.GetSection("JWT")
            : _configuration.GetSection("Mobile");

        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.ASCII.GetBytes(settings["SecretKey"])
            ),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = false,
            ValidIssuer = settings["ValidIssuer"],
            ValidAudience = settings["ValidAudience"]
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        SecurityToken securityToken;
        var principal = tokenHandler.ValidateToken(
            token,
            tokenValidationParameters,
            out securityToken
        );
        var jwtToken = securityToken as JwtSecurityToken;

        if (
            jwtToken == null
            || !jwtToken.Header.Alg.Equals(
                SecurityAlgorithms.HmacSha256,
                StringComparison.InvariantCultureIgnoreCase
            )
        )
            throw new SecurityTokenException("Invalid token");

        return principal;
    }

    private async Task SaveRefreshTokenToRedis(
        string userID,
        string refreshToken,
        DateTime expiryDate
    )
    {
        var db = _redis.GetDatabase();
        var key = $"refresh_token:{userID}";
        var value = JsonSerializer.Serialize(new { Token = refreshToken, ExpiryDate = expiryDate });

        // Set the refresh token in Redis with expiration
        var expiryTimeSpan = expiryDate - DateTime.UtcNow;
        await db.StringSetAsync(key, value, expiryTimeSpan);
    }

    private async Task<(string Token, DateTime ExpiryDate)?> GetRefreshTokenFromRedis(string userId)
    {
        try
        {
            var db = _redis.GetDatabase();
            var key = $"refresh_token:{userId}";
            var value = await db.StringGetAsync(key);

            if (!value.HasValue)
                return null;

            using var document = JsonDocument.Parse(value.ToString());
            var root = document.RootElement;

            if (
                !root.TryGetProperty("Token", out var tokenElement)
                || !root.TryGetProperty("ExpiryDate", out var expiryElement)
            )
                return null;

            return (tokenElement.GetString(), expiryElement.GetDateTime());
        }
        catch (JsonException ex)
        {
            Console.WriteLine("Error: " + ex.Message);
            return null;
        }
    }

    private async Task RemoveRefreshTokenFromRedis(string userId)
    {
        var db = _redis.GetDatabase();
        var key = $"refresh_token:{userId}";
        await db.KeyDeleteAsync(key);
    }

    #endregion
}