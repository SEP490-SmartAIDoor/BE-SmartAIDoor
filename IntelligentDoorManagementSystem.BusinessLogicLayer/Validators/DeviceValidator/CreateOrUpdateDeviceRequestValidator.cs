using BusinessLogicLayer.Models.Requests.DeviceRequest;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.DeviceValidator;

public class CreateOrUpdateDeviceRequestValidator : AbstractValidator<CreateOrUpdateDeviceRequest>
{
    public CreateOrUpdateDeviceRequestValidator()
    {
        RuleFor(x => x.DeviceName)
            .NotEmpty().WithMessage("Tên thiết bị là bắt buộc")
            .MaximumLength(100).WithMessage("Tên thiết bị không được vượt quá 100 ký tự")
            .Matches(@"^[\p{L}0-9\s\-_\.]+$")
            .WithMessage(
                "Tên thiết bị chỉ có thể chứa chữ cái (bao gồm tiếng Việt), số, khoảng trắng, gạch ngang, gạch dưới và dấu chấm");

        RuleFor(x => x.SerialNumber)
            .NotEmpty().WithMessage("Số sê-ri là bắt buộc")
            .MaximumLength(50).WithMessage("Số sê-ri không được vượt quá 50 ký tự")
            .Matches(@"^[A-Z0-9\-]+$")
            .WithMessage("Số sê-ri chỉ có thể chứa chữ cái in hoa, số và gạch ngang");

        RuleFor(x => x.ManufactureDate)
            .NotEmpty().WithMessage("Ngày sản xuất là bắt buộc")
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Ngày sản xuất không thể ở tương lai");

        RuleFor(x => x.Manufacturer)
            .NotEmpty().WithMessage("Nhà sản xuất là bắt buộc")
            .MaximumLength(100).WithMessage("Tên nhà sản xuất không được vượt quá 100 ký tự");

        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("Model là bắt buộc")
            .MaximumLength(50).WithMessage("Model không được vượt quá 50 ký tự");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Giá phải lớn hơn 0");

        RuleFor(x => x.Status)
            .Must(status => !status.HasValue ||
                            (status.HasValue && (status.Value == DeviceStatus.AVAILABLE
                                                 || status.Value == DeviceStatus.INSTALLED
                                                 || status.Value == DeviceStatus.MAINTENANCE)))
            .WithMessage("Trạng thái phải là AVAILABLE, INSTALLED, hoặc MAINTENANCE")
            .When(x => x.Status.HasValue);

        RuleFor(x => x.LastMaintenanceDate)
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Ngày bảo trì cuối cùng không thể ở tương lai")
            .GreaterThanOrEqualTo(x => x.ManufactureDate)
            .WithMessage("Ngày bảo trì cuối cùng không thể sớm hơn ngày sản xuất")
            .When(x => x.LastMaintenanceDate.HasValue);
    }
}