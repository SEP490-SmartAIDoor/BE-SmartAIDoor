using BusinessLogicLayer.Models.Requests.DeviceRequest;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;

public class CreateOrUpdateDeviceRequestValidator : AbstractValidator<CreateOrUpdateDeviceRequest>
{
    public CreateOrUpdateDeviceRequestValidator()
    {
        RuleFor(x => x.DeviceName)
            .NotEmpty().WithMessage("Device name is required")
            .MaximumLength(100).WithMessage("Device name cannot exceed 100 characters")
            .Matches(@"^[\p{L}0-9\s\-_\.]+$")
            .WithMessage(
                "Device name can only contain letters (including Vietnamese), numbers, spaces, hyphens, underscores, and dots");

        RuleFor(x => x.SerialNumber)
            .NotEmpty().WithMessage("Serial number is required")
            .MaximumLength(50).WithMessage("Serial number cannot exceed 50 characters")
            .Matches(@"^[A-Z0-9\-]+$")
            .WithMessage("Serial number can only contain uppercase letters, numbers, and hyphens");

        RuleFor(x => x.ManufactureDate)
            .NotEmpty().WithMessage("Manufacture date is required")
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Manufacture date cannot be in the future");

        RuleFor(x => x.Manufacturer)
            .NotEmpty().WithMessage("Manufacturer is required")
            .MaximumLength(100).WithMessage("Manufacturer name cannot exceed 100 characters");

        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("Model is required")
            .MaximumLength(50).WithMessage("Model cannot exceed 50 characters");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than 0");

        RuleFor(x => x.Status)
            .Must(status => !status.HasValue ||
                            (status.HasValue && (status.Value == DeviceStatus.AVAILABLE
                                                 || status.Value == DeviceStatus.INSTALLED
                                                 || status.Value == DeviceStatus.MAINTENANCE)))
            .WithMessage("Status must be either AVAILABLE, INSTALLED, or MAINTENANCE")
            .When(x => x.Status.HasValue);

        RuleFor(x => x.LastMaintenanceDate)
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Last maintenance date cannot be in the future")
            .GreaterThanOrEqualTo(x => x.ManufactureDate)
            .WithMessage("Last maintenance date cannot be earlier than manufacture date")
            .When(x => x.LastMaintenanceDate.HasValue);
    }
}