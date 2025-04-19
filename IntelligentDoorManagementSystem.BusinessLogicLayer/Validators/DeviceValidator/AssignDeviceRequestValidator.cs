using BusinessLogicLayer.Models.Requests.DeviceRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;

public class AssignDeviceRequestValidator : AbstractValidator<AssignDeviceBatchRequest>
{
    public AssignDeviceRequestValidator()
    {
        RuleFor(x => x.DeviceID)
            .NotEmpty().WithMessage("ID thiết bị là bắt buộc");

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Ngày bắt đầu lắp đặt là bắt buộc")
            .Must(BeValidDate).WithMessage("Ngày bắt đầu không hợp lệ")
            .Must(BeInFutureOrPresent).WithMessage("Ngày bắt đầu phải là ngày hiện tại hoặc tương lai");
    }

    private bool BeValidDate(DateTime date)
    {
        return date != default && date > new DateTime(1900, 1, 1) && date < new DateTime(2100, 1, 1);
    }

    private bool BeInFutureOrPresent(DateTime date)
    {
        return date.Date >= DateTime.Today;
    }
}