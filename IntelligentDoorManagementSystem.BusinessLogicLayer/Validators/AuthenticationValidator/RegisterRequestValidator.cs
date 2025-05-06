using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories; // giả sử IRepository ở đây
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    private readonly IUserRepository _userRepo;

    public RegisterRequestValidator(IUserRepository userRepo)
    {
        _userRepo = userRepo;

        CascadeMode = CascadeMode.Continue;

        RuleFor(x => x)
            .NotNull()
            .WithMessage("Dữ liệu yêu cầu không được để trống.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Vui lòng nhập email.")
            .EmailAddress().WithMessage("Email không hợp lệ.")
            .MustAsync(EmailUnique).WithMessage(email => $"Email '{email.Email}' đã được sử dụng.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Vui lòng nhập số điện thoại.")
            .Matches(@"^\+?\d{10,15}$").WithMessage("Số điện thoại không hợp lệ.")
            .MustAsync(async (phone, ct) => !(await _userRepo.PhoneExistsAsync(phone)))
            .WithMessage((req, phone) => $"Số điện thoại '{phone}' đã được sử dụng.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu.")
            .MinimumLength(8).WithMessage("Mật khẩu phải có ít nhất 8 ký tự.")
            .Matches("[A-Z]").WithMessage("Mật khẩu phải chứa ít nhất một chữ cái hoa.")
            .Matches("[a-z]").WithMessage("Mật khẩu phải chứa ít nhất một chữ cái thường.")
            .Matches(@"\d").WithMessage("Mật khẩu phải chứa ít nhất một chữ số.")
            .Must(ContainsSpecialCharacter).WithMessage("Mật khẩu phải chứa ít nhất một ký tự đặc biệt (!@#$...).");

        RuleFor(x => x.DateOfBirth)
            .NotEmpty().WithMessage("Vui lòng nhập ngày sinh.")
            .LessThan(DateTime.Now).WithMessage("Ngày sinh phải nhỏ hơn ngày hiện tại.")
            .GreaterThan(DateTime.Now.AddYears(-120)).WithMessage("Ngày sinh không hợp lệ.");
    }

    private async Task<bool> EmailUnique(string email, CancellationToken ct)
    {
        var user = await _userRepo.GetUserByEmailAsync(email);
        return user == null;
    }

    private bool ContainsSpecialCharacter(string password)
    {
        const string special = "!@#$%^&*(),.?\":{}|<>";
        return password?.Any(c => special.Contains(c)) == true;
    }
}
