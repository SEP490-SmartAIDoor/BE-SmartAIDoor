using BusinessLogicLayer.Models.Requests;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.EmployeeSchedule;

public class CreateOrUpdateEmployeeScheduleValidator : AbstractValidator<CreateOrUpdateEmployeeScheduleRequest>
{
    public CreateOrUpdateEmployeeScheduleValidator()
    {
        RuleFor(x => x.EmployeeID)
            .NotEmpty().WithMessage("EmployeeID không được để trống");

        RuleFor(x => x.TimeSlotID)
            .NotEmpty().WithMessage("TimeSlotID không được để trống");

        RuleFor(x => x.Timestamp)
            .NotEmpty().WithMessage("Timestamp không được để trống")
            .Must(x => x.Date >= DateTime.Now.Date)
            .WithMessage("Timestamp phải từ ngày hiện tại trở đi");

        RuleFor(x => x.WorkingHours)
            .GreaterThan(0).WithMessage("Số giờ làm việc phải lớn hơn 0");
    }
}