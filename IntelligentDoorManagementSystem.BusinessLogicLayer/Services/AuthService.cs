using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class AuthService : IAuthService
{
    private readonly IConfigurationSection _googleSettings;
    private readonly IConfiguration _configuration;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfigurationSection _jwtSettings;

    public AuthService(IConfiguration configuration, UserManager<ApplicationUser> userManager)
    {
        _configuration = configuration;
        _googleSettings = _configuration.GetSection("GoogleAuthSettings:Google");
        _userManager = userManager;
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
            throw new Exception("Invalid Google token.");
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

        var roles = await _userManager.GetRolesAsync(user);
        foreach (var role in roles) claims.Add(new Claim(ClaimTypes.Role, role));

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
        var info = new UserLoginInfo(externalAuth.Provider, payLoad.Subject, externalAuth.Provider);
        var user = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
        user = await _userManager.Users.FirstOrDefaultAsync(u => u.Email == payLoad.Email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                PersonName = payLoad.Name,
                Email = payLoad.Email,
                IsActive = true,
                //CreatedDate = DateTime.Now,
            };
            var result = await _userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                return new ExternalAuthResponse { IsSucceed = false, ErrorMessage = "Failed to create user account." };
            }

            var roleName = "Customer";
            var existingClaims = await _userManager.GetClaimsAsync(user);
            if (!existingClaims.Any(c => c.Type == ClaimTypes.Role && c.Value == roleName))
            {
                await _userManager.AddClaimAsync(user, new Claim(ClaimTypes.Role, roleName));
            }
        }

        var logins = await _userManager.GetLoginsAsync(user);
        if (!logins.Any(l => l.LoginProvider == externalAuth.Provider && l.ProviderKey == payLoad.Subject))
        {
            await _userManager.AddLoginAsync(user, info);
        }

        var token = await GenerateToken(user);
        return new ExternalAuthResponse
        {
            Token = token,
            IsSucceed = true,
            Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault(),
            UserId = user.Id.ToString(),
            Email = user.Email
        };
    }
}