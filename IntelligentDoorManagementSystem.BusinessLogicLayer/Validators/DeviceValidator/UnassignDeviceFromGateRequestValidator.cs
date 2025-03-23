using BusinessLogicLayer.Models.Requests.DeviceRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;

public class UnassignDeviceFromGateRequestValidator : AbstractValidator<UnassignDeviceFromGateRequest>
{
    public UnassignDeviceFromGateRequestValidator()
    {
        RuleFor(x => x.DeviceId)
            .NotEmpty().WithMessage("ID thiết bị là bắt buộc")
            .NotEqual(Guid.Empty).WithMessage("ID thiết bị không hợp lệ");

        RuleFor(x => x.GateId)
            .NotEmpty().WithMessage("ID cổng là bắt buộc")
            .NotEqual(Guid.Empty).WithMessage("ID cổng không hợp lệ");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Số lượng thiết bị phải lớn hơn 0")
            .LessThanOrEqualTo(1000).WithMessage("Số lượng thiết bị không được vượt quá 1000");
    }
}