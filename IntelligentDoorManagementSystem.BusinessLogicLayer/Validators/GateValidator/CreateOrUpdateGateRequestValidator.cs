using BusinessLogicLayer.Models.Requests.GateRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.GateValidator;

public class CreateOrUpdateGateRequestValidator : AbstractValidator<CreateOrUpdateGateRequest>
{
    public CreateOrUpdateGateRequestValidator()
    {
        RuleFor(x => x.GateName)
            .NotEmpty().WithMessage("Gate name is required")
            .MaximumLength(100).WithMessage("Gate name cannot exceed 100 characters")
            .Matches("^[a-zA-Z0-9 -_]*$")
            .WithMessage("Gate name can only contain letters, numbers, spaces, hyphens and underscores");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Price must be greater than or equal to 0");

        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("Model is required")
            .MaximumLength(50).WithMessage("Model cannot exceed 50 characters");

        When(x => x.GateStatus.HasValue, () =>
        {
            RuleFor(x => x.GateStatus)
                .IsInEnum().WithMessage("Invalid gate status");
        });

        RuleFor(x => x.LastMaintenanceDate)
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Last maintenance date cannot be in the future")
            .When(x => x.LastMaintenanceDate.HasValue);

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than 0")
            .LessThanOrEqualTo(1000).WithMessage("Quantity cannot exceed 1000 units");
    }
}