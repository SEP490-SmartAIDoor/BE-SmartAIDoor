using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AutoMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using StackExchange.Redis;
using Role = SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Role;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IConfiguration _configuration;
    private readonly IEmailService _emailService;
    private readonly IConnectionMultiplexer _redis;

    public AuthService(IUnitOfWork unitOfWork, IMapper mapper, IConfiguration configuration,IConnectionMultiplexer redis,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _configuration = configuration;
        _redis = redis;
        _emailService = emailService;
        
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest model)
    {
        // Kiểm tra xem người dùng đã tồn tại chưa
        var existingUser = await _unitOfWork.GetRepository<IUserRepository>().GetUserByEmailAsync(model.Email);
        if (existingUser != null)
            throw new Exception("User already exists.");

        // Tạo OTP
        var otp = GenerateOtp();
        var otpExpiration = TimeSpan.FromMinutes(double.Parse(_configuration["SMTP:expiryInMinutes"]));

        // Lưu OTP vào Redis
        var redisDb = _redis.GetDatabase();
        await redisDb.StringSetAsync($"OTP:{model.Email}", otp, otpExpiration);

        // Tạo người dùng mới
        var user = _mapper.Map<ApplicationUser>(model);
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
        await _unitOfWork.GetRepositoryByEntity<ApplicationUser>().AddAsync(user);

        // Gửi mail OTP và lưu thông tin người dùng song song
        var saveUserTask = _unitOfWork.SaveChangesAsync();
        var sendOtpEmailTask = _emailService.SendEmailAsync(
            model.Email,
            "Your OTP Code",
            otp, // Giá trị OTP
            int.Parse(_configuration["SMTP:expiryInMinutes"])
        );


        await Task.WhenAll(saveUserTask, sendOtpEmailTask);

        return new AuthResponse
        {
            Message = "User registered successfully. OTP sent to your email.",
            Email = model.Email
        };
    }

    private string GenerateOtp()
    {
        var random = new Random();
        return random.Next(100000, 999999).ToString(); // Tạo OTP 6 chữ số
    }
    
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        // Validate the user credentials
        var user = await _unitOfWork.GetRepository<IUserRepository>().GetUserByEmailAsync(request.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.PasswordHash, user.PasswordHash))
            throw new Exception("Invalid credentials.");

        // Generate JWT token
        return await GenerateJwtToken(user);
    }

    private async Task<AuthResponse> GenerateJwtToken(ApplicationUser user)
    {
        var jwtSettings = _configuration.GetSection("JWT");
        var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwtSettings["ValidIssuer"],
            audience: jwtSettings["ValidAudience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpiryMinutes"])),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
        );

        return new AuthResponse
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Expiration = token.ValidTo
        };
    }
    public async Task GenerateRolesAsync()
    {
        var roleRepository = _unitOfWork.RoleRepository;
        var roles = new List<string> { "Admin", "Manager", "TechnicalStaff", "Customer" };

        foreach (var roleName in roles)
        {
            var existingRole = await roleRepository.GetRoleByNameAsync(roleName);
            if (existingRole == null)
            {
                var role = new Role
                {
                    RoleName = roleName,
                    CreatedBy = "system",
                    CreatedDate = DateTime.UtcNow
                };
                await roleRepository.AddAsync(role);
            }
        }

        await _unitOfWork.SaveChangesAsync();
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


}
