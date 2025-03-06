using BusinessLogicLayer.Models.Requests.DeviceRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;

public class AssignDeviceRequestValidator : AbstractValidator<AssignDeviceBatchRequest>
{
    public AssignDeviceRequestValidator()
    {
        RuleFor(x => x.GateID)
            .NotEmpty().WithMessage("ID cổng là bắt buộc");

        RuleFor(x => x.InstallDate)
            .NotEmpty().WithMessage("Ngày lắp đặt là bắt buộc");

        RuleFor(x => x.Quantity)
            .NotEmpty().WithMessage("Số lượng là bắt buộc")
            .GreaterThan(0).WithMessage("Số lượng phải lớn hơn 0");
    }
}