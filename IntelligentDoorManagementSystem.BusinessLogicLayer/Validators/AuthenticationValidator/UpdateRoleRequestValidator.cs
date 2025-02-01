using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.AuthenticationValidator;

public class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        RuleFor(x => x.UserID)
            .NotEmpty()
            .WithMessage("UserID is required.")
            .NotEqual(Guid.Empty)
            .WithMessage("UserID cannot be an empty GUID.");

        RuleFor(x => x.RoleName)
            .NotEmpty()
            .WithMessage("Role Name is required.")
            .Must(role =>
                new[] { "ADMIN", "TECHNICALSTAFF", "MANAGER", "CUSTOMER" }.Contains(role.ToUpper())
            )
            .WithMessage(
                "Invalid Role Name. Allowed values are ADMIN, TECHNICALSTAFF, MANAGER, CUSTOMER."
            );
    }
}
