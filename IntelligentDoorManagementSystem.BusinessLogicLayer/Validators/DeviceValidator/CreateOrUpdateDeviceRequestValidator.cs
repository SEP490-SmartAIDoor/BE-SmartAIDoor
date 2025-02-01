// using BusinessLogicLayer.Models.Requests.DeviceRequest;
// using FluentValidation;
//
// namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;
//
// public class DeviceRequestValidator : AbstractValidator<CreateOrUpdateDeviceRequest>
// {
//     public DeviceRequestValidator()
//     {
//         RuleFor(x => x.DeviceName)
//             .NotEmpty().WithMessage("Device name is required")
//             .MaximumLength(100);
//
//         RuleFor(x => x.SerialNumber)
//             .NotEmpty().WithMessage("Serial number is required")
//             .MaximumLength(10);
//
//         RuleFor(x => x.Manufacturer)
//             .NotEmpty().WithMessage("Manufacturer is required")
//             .MaximumLength(100);
//
//         RuleFor(x => x.Model)
//             .MaximumLength(DeviceConstants.MAX_MODEL_LENGTH);
//
//         RuleFor(x => x.GateID)
//             .NotEmpty().WithMessage("Gate ID is required");
//
//         RuleFor(x => x.InstallDate)
//             .NotEmpty().WithMessage("Install date is required")
//             .Must(date => date <= DateTime.Now);
//     }
// }