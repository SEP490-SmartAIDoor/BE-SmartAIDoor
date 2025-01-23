using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class AuthService : IAuthService
{
    private readonly IConfigurationSection _googleSettings;
    private readonly IConfiguration _configuration;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfigurationSection _jwtSettings;

    public AuthService(IConfiguration configuration, IUnitOfWork unitOfWork)
    {
        _configuration = configuration;
        _googleSettings = _configuration.GetSection("GoogleAuthSettings:Google");
        _unitOfWork = unitOfWork;
        _jwtSettings = _configuration.GetSection("JWT");
    }

    public async Task<GoogleJsonWebSignature.Payload> VerifyGoogleToken(ExternalAuthRequest externalAuth)
    {
        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings()
            {
                Audience = new List<string>() { _googleSettings.GetSection("ClientId").Value }
            };
            var payLoad = await GoogleJsonWebSignature.ValidateAsync(externalAuth.IdToken, settings);
            return payLoad;
        }
        catch (Exception e)
        {
            throw new Exception($"Invalid Google token: {e.Message}");
        }
    }

    private async Task<string> GenerateJwtToken(ApplicationUser user, List<UserRole> userRoles)
    {
        var jwtSettings = _configuration.GetSection("JWT");
        var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]);

        var claims = new List<Claim>
        {
            new Claim("uid", user.Id.ToString()),
            new Claim("email", user.Email),
            new Claim("name", user.PersonName),
            new Claim("role", userRoles.FirstOrDefault()?.Role?.RoleName ?? "CUSTOMER")
        };

        var tokenDescriptor = new JwtSecurityToken(
            issuer: jwtSettings["ValidIssuer"],
            audience: jwtSettings["ValidAudience"],
            claims: claims,
            expires: DateTime.Now.AddMinutes(Convert.ToDouble(jwtSettings["ExpiryMinutes"])),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(secretKey),
                SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }


    private async Task<List<Claim>> GetClaims(ApplicationUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.Email)
        };
        var roles = _unitOfWork.UserRoleRepository.GetQueryable()
            .Where(ur => ur.UserID == user.Id)
            .ToList();
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role.Role.RoleName));
        }

        return claims;
    }

    private JwtSecurityToken GenerateTokenOptions(SigningCredentials signingCredentials, List<Claim> claims)
    {
        var tokenOptions = new JwtSecurityToken(
            _jwtSettings["ValidIssuer"],
            _jwtSettings["ValidAudience"],
            claims,
            expires: DateTime.Now.AddMinutes(Convert.ToDouble(_jwtSettings["expiryInMinutes"])),
            signingCredentials: signingCredentials);

        return tokenOptions;
    }

    private SigningCredentials GetSigningCredentials()
    {
        var key = Encoding.UTF8.GetBytes(_jwtSettings.GetSection("Secret").Value);
        var secret = new SymmetricSecurityKey(key);

        return new SigningCredentials(secret, SecurityAlgorithms.HmacSha256);
    }

    public async Task<ExternalAuthResponse> HandleExternalLogin(ExternalAuthRequest externalAuth)
    {
        var payLoad = await VerifyGoogleToken(externalAuth);
        if (payLoad == null)
            return new ExternalAuthResponse { IsSucceed = false, ErrorMessage = "Invalid External Authentication" };

        // Kiểm tra người dùng đã tồn tại chưa
        var user = await _unitOfWork.UserRepository.GetQueryable().FirstOrDefaultAsync(u => u.Email == payLoad.Email);

        if (user == null)
        {
            // Nếu người dùng chưa tồn tại, tạo mới
            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                PersonName = payLoad.Name,
                Email = payLoad.Email,
                IsActive = true,
                CreatedDate = DateTime.Now,
                Code = GenerateCode(),
                PasswordHash = "123@123",
                CreatedBy = "admin"
            };

            await _unitOfWork.UserRepository.AddAsync(user);
            await _unitOfWork.SaveChangesAsync();

            // Gán vai trò "CUSTOMER" cho người dùng mới nếu chưa có vai trò
            var existingClaims = await _unitOfWork.UserRoleRepository.GetQueryable()
                .Where(ur => ur.UserID == user.Id)
                .ToListAsync();

            if (!existingClaims.Any())
            {
                var userRole = new UserRole
                {
                    UserID = user.Id,
                    RoleID = await _unitOfWork.RoleRepository.GetQueryable().Where(r => r.RoleName == "CUSTOMER")
                        .Select(r => r.Id).FirstOrDefaultAsync(),
                    CreatedDate = DateTime.Now,
                    CreatedBy = "admin",
                    Code = GenerateCode()
                };
                await _unitOfWork.UserRoleRepository.AddAsync(userRole);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        // Kiểm tra xem người dùng đã đăng nhập với provider này chưa
        var logins = await _unitOfWork.UserRoleRepository.GetQueryable()
            .Where(ur => ur.UserID == user.Id)
            .Include(ur => ur.Role)
            .ToListAsync();

        var roleName = logins.FirstOrDefault()?.Role.RoleName;

        // Tạo JWT cho người dùng
        var token = await GenerateJwtToken(user, logins);

        return new ExternalAuthResponse
        {
            Token = token,
            IsSucceed = true,
            Role = roleName,
            UserId = user.Id.ToString(),
            Email = user.Email
        };
    }

    public async Task<SeedRolesResponse> SeedRolesAsync()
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
            return new SeedRolesResponse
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

        return new SeedRolesResponse
        {
            IsSucceed = true,
            Token = "Role seeding done successfully"
        };
    }

    private static string GenerateCode()
    {
        Random random = new Random();
        int number = random.Next(100, 1000);
        return $"US{number}";
    }
}