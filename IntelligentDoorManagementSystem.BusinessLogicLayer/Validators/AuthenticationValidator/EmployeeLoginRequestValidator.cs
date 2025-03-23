using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators;

public class EmployeeLoginRequestValidator : AbstractValidator<EmployeeLoginRequest>
{
    public EmployeeLoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Invalid Email Address.");

        RuleFor(x => x.Code)
            .NotEmpty()
            .WithMessage("Code is required.")
            .MinimumLength(10)
            .WithMessage("Code must be at least 10 characters long.");
    }
}