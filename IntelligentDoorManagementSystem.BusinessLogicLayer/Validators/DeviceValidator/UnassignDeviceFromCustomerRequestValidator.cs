using BusinessLogicLayer.Models.Requests.DeviceRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;

public class UnassignDeviceFromCustomerRequestValidator : AbstractValidator<UnassignDeviceFromCustomerRequest>
{
    public UnassignDeviceFromCustomerRequestValidator()
    {
        RuleFor(x => x.UserID)
            .NotEmpty().WithMessage("ID người dùng là bắt buộc")
            .NotEqual(Guid.Empty).WithMessage("ID người dùng không hợp lệ");

        RuleFor(x => x.DeviceId)
            .NotEmpty().WithMessage("ID thiết bị là bắt buộc")
            .NotEqual(Guid.Empty).WithMessage("ID thiết bị không hợp lệ");
    }
}