using BusinessLogicLayer.Models.Requests.UserRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.UserValidator;

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required!")
            .EmailAddress()
            .WithMessage("Invalid Email Address");
        RuleFor(x => x.PersonName)
            .NotEmpty()
            .WithMessage("Name is required!");
        RuleFor(x => x.DateOfBirth)
            .LessThanOrEqualTo(DateTime.Today)
            .WithMessage("Ngày sinh không được vượt quá ngày hôm nay");
    }
}