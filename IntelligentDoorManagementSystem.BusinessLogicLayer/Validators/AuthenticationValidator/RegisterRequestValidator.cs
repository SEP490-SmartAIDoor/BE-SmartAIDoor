using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.AuthenticationValidator;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    private bool ContainsSpecialCharacter(string password)
    {
        var specialCharacters = "!@#$%^&*(),.?\":{}|<>";
        return password.Any(c => specialCharacters.Contains(c));
    }

    public RegisterRequestValidator()
    {
        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("Password is required.")
            .MinimumLength(8)
            .WithMessage("Password must be at least 8 characters.")
            .Matches(@"[A-Z]")
            .WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]")
            .WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"\d")
            .WithMessage("Password must contain at least one number.")
            .Must(ContainsSpecialCharacter)
            .WithMessage("Password must contain at least one special character.");
        RuleFor(x => x.DateOfBirth)
            .NotEmpty()
            .WithMessage("Date of Birth is required.")
            .LessThan(DateTime.Now)
            .WithMessage("Date of Birth must be in the past.")
            .GreaterThan(DateTime.Now.AddYears(-120))
            .WithMessage("Date of Birth is not valid.");
    }
}
