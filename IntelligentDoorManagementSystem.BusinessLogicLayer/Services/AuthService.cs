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
            Console.WriteLine($"Google token validation failed: {e.Message}");
            throw new Exception($"Invalid Google token: {e.Message}");
        }
    }

    private async Task<String> GenerateToken(ApplicationUser user)
    {
        var singingCredentials = GetSigningCredentials();
        var claims = await GetClaims(user);
        var tokenOptions = GenerateTokenOptions(singingCredentials, claims);
        var token = new JwtSecurityTokenHandler().WriteToken(tokenOptions);
        return token;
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
            };
        
            await _unitOfWork.UserRepository.AddAsync(user);

            // Gán vai trò "CUSTOMER" cho người dùng mới nếu chưa có vai trò
            var existingClaims = await _unitOfWork.UserRoleRepository.GetQueryable()
                .Where(ur => ur.UserID == user.Id)
                .ToListAsync();
        
            if (!existingClaims.Any())
            {
                var userRole = new UserRole { UserID = user.Id, RoleID = await _unitOfWork.RoleRepository.GetQueryable().Where(r => r.RoleName == "CUSTOMER").Select(r => r.Id).FirstOrDefaultAsync() };
                await _unitOfWork.UserRoleRepository.AddAsync(userRole);
            }
        }

        // Kiểm tra xem người dùng đã đăng nhập với provider này chưa
        var logins = await _unitOfWork.UserRoleRepository.GetQueryable()
            .Where(ur => ur.UserID == user.Id)
            .Include(ur => ur.Role)
            .ToListAsync();
        
        var roleName = logins.FirstOrDefault()?.Role.RoleName;

        var token = await GenerateToken(user);

        return new ExternalAuthResponse
        {
            Token = token,
            IsSucceed = true,
            Role = roleName,
            UserId = user.Id.ToString(),
            Email = user.Email
        };
    }

}