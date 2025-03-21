using BusinessLogicLayer.Models.Requests.DeviceRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;

public class AssignDeviceToCustomerRequestValidator : AbstractValidator<AssignDeviceToCustomerRequest>
{
    public AssignDeviceToCustomerRequestValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("UserID là bắt buộc");

        RuleFor(x => x.DeviceId)
            .NotEmpty().WithMessage("DeviceID là bắt buộc");
        
        RuleFor(x => x.CompanyId)
            .NotEmpty().WithMessage("DeviceID là bắt buộc");

        RuleFor(x => x.Quantity)
            .NotEmpty().WithMessage("Số lượng là bắt buộc")
            .GreaterThan(0).WithMessage("Số lượng phải lớn hơn 0");
    }
}