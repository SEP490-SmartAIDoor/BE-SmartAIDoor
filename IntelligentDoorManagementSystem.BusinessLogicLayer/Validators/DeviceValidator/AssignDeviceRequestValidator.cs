using BusinessLogicLayer.Models.Requests.DeviceRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;

public class AssignDeviceRequestValidator : AbstractValidator<AssignDeviceBatchRequest>
{
    public AssignDeviceRequestValidator()
    {
        RuleFor(x => x.GateID)
            .NotEmpty().WithMessage("Gate ID is required");

        RuleFor(x => x.InstallDate)
            .NotEmpty().WithMessage("Install date is required")
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Install date cannot be in the future");

        RuleFor(x => x.Quantity)
            .NotEmpty().WithMessage("Quantity is required")
            .GreaterThan(0).WithMessage("Quantity must be greater than 0");
    }
}