using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AutoMapper;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IConfiguration _configuration;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<UpdateRoleRequest> _updateRoleValidator;
    
    public AuthService(
        IUnitOfWork unitOfWork, 
        IMapper mapper, 
        IConfiguration configuration,
        IValidator<LoginRequest> loginValidator,
        IValidator<UpdateRoleRequest> updateRoleValidator)
    {
        _loginValidator = loginValidator;
        _updateRoleValidator = updateRoleValidator;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _configuration = configuration;
    }

    public async Task<AuthResponse> SeedRolesAsync()
    {
        var roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();

        // Check if roles already exist
        var existingRoles = await roleRepository.GetAll();
        var roleNames = existingRoles.Select(r => r.RoleName).ToList();

        if (roleNames.Contains("ADMIN") &&
            roleNames.Contains("TECHNICALSTAFF") &&
            roleNames.Contains("MANAGER") &&
            roleNames.Contains("CUSTOMER"))
        {
            return new AuthResponse
            {
                IsSucceed = true,
                Token = "Roles seeding is already done"
            };
        }

        // Create roles if they don't exist
        var roles = new List<Role>
        {
            new Role { Id = Guid.NewGuid(), RoleName = "ADMIN" },
            new Role { Id = Guid.NewGuid(), RoleName = "TECHNICALSTAFF" },
            new Role { Id = Guid.NewGuid(), RoleName = "MANAGER" },
            new Role { Id = Guid.NewGuid(), RoleName = "CUSTOMER" }
        };

        foreach (var role in roles)
        {
            if (!roleNames.Contains(role.RoleName))
            {
                await roleRepository.AddAsync(role);
            }
        }

        await _unitOfWork.SaveChangesAsync();

        return new AuthResponse
        {
            IsSucceed = true,
            Token = "Role seeding done successfully"
        };
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest model)
    {
        var userRepository = _unitOfWork.GetRepository<IUserRepository>();
        
        // Check if user exists
        var existingUser = await userRepository.GetUserByEmailAsync(model.Email);
        if (existingUser != null)
        {
            return new AuthResponse
            {
                IsSucceed = false,
                Token = "Email Already Exists"
            };
        }

        // Create new user
        var newUser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = model.Email,
            PersonName = model.PersonName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.PasswordHash),
            VerifyTokenExpires = DateTime.Now.AddHours(24),
            CreatedDate = DateTime.UtcNow,
            IsActive = false
        };

        await userRepository.AddAsync(newUser);

        // Assign CUSTOMER role by default
        var roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();
        var customerRole = await roleRepository.GetQueryable().FirstOrDefaultAsync(r => r.RoleName == "CUSTOMER");

        var userRole = new UserRole
        {
            UserID = newUser.Id,
            RoleID = customerRole.Id,
        };

        await _unitOfWork.GetRepositoryByEntity<UserRole>().AddAsync(userRole);
        await _unitOfWork.SaveChangesAsync();

        return new AuthResponse
        {
            IsSucceed = true,
            Token = "Account created successfully"
        };
    }
    
    public async Task<AuthResponse> LoginAsync(LoginRequest loginRequest)
    {
        // Check for null parameter
        if (loginRequest == null)
            throw new ArgumentNullException(nameof(loginRequest));
        
        // Validate LoginRequest using FluentValidations
        ValidationResult loginRequestValidationResult = await _loginValidator.ValidateAsync(loginRequest);
        if (!loginRequestValidationResult.IsValid)
        {
            string errors = string.Join(", ",
                loginRequestValidationResult.Errors
                    .Select(temp => temp.ErrorMessage));
            throw new ArgumentException(errors);
        }
        
        // Validate the user credentials
        var userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        var userRolesRepository = _unitOfWork.GetRepositoryByEntity<UserRole>();
        
        var user = await userRepository.GetQueryable().SingleOrDefaultAsync(u => u.Email == loginRequest.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(loginRequest.Password, user.PasswordHash))
        {
            return new AuthResponse
            {
                IsSucceed = false,
                Token = "Invalid Credentials"
            };
        }

        if (!user.IsActive)
        {
            return new AuthResponse()
            {
                IsSucceed = false,
                Token = "Account not verified!"
            };
        }
        
        var userRoles = await userRolesRepository.GetQueryable()
            .Include(ur => ur.Role)
            .Where(ur => ur.UserID == user.Id && !ur.IsDeleted)
            .ToListAsync();
        
        // Generate JWT token
        var authResponse = await GenerateJwtToken(user, userRoles);
        return authResponse;
    }

    public async Task<UpdateRoleResponse> UpdateUserRole(UpdateRoleRequest updateRoleRequest)
    {
        try
        {
            // Check for null parameter
            if (updateRoleRequest == null)
                throw new ArgumentNullException(nameof(updateRoleRequest));

            // Validate UpdateUserRoleRequest using FluentValidations
            ValidationResult updateUserRoleRequestValidationResult = await _updateRoleValidator.ValidateAsync(updateRoleRequest);
            if (!updateUserRoleRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    updateUserRoleRequestValidationResult.Errors
                        .Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }
            
            var userRoleRepository = _unitOfWork.GetRepositoryByEntity<UserRole>();
            var roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();

            var role = await roleRepository.GetQueryable()
                .SingleOrDefaultAsync(r => r.RoleName == updateRoleRequest.RoleName);

            if (role == null)
            {
                return new UpdateRoleResponse()
                {
                    IsSucceed = false,
                    Message = "Role not found!"
                };
            }

            // Get existing user roles
            var existingUserRoles = await userRoleRepository.GetQueryable()
                .Where(ur => ur.UserID == updateRoleRequest.UserID).ToListAsync();

            foreach (var userRole in existingUserRoles)
            {
                await userRoleRepository.DeleteAsync(userRole.Id);
            }

            // Add new role
            var newUserRole = new UserRole
            {
                Id = Guid.NewGuid(),
                UserID = updateRoleRequest.UserID,
                RoleID = role.Id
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
            return new UpdateRoleResponse()
            {
                IsSucceed = false,
                Message = $"Error while updating role: {ex.Message}"
            };
        }
    }

    #region Helper Method

    private async Task<AuthResponse> GenerateJwtToken(ApplicationUser user, IEnumerable<UserRole> userRoles)
    {
        var jwtSettings = _configuration.GetSection("JWT");
        var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Add role claims
        foreach (var userRole in userRoles)
        {
            if (userRole.Role != null)
            {
                claims.Add(new Claim(ClaimTypes.Role, userRole.Role.RoleName));
            }
        }

        var token = new JwtSecurityToken(
            issuer: jwtSettings["ValidIssuer"],
            audience: jwtSettings["ValidAudience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpiryMinutes"])),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
        );

        var roleName = userRoles.FirstOrDefault()?.Role?.RoleName ?? "CUSTOMER";

        return new AuthResponse
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Expiration = token.ValidTo,
            IsSucceed = true,
            Role = roleName,
            UserId = user.Id
        };
    }

    #endregion
}