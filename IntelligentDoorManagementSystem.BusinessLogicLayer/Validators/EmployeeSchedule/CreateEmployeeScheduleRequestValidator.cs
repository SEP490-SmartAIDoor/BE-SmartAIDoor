using BusinessLogicLayer.Models.Requests;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.EmployeeSchedule;

public class CreateEmployeeScheduleRequestValidator : AbstractValidator<CreateEmployeeScheduleRequest>
{
    public CreateEmployeeScheduleRequestValidator()
    {
        RuleFor(x => x.EmployeeID)
            .NotEmpty().WithMessage("EmployeeID không được để trống");

        RuleFor(x => x.Timestamp)
            .NotEmpty().WithMessage("Timestamp không được để trống")
            .Must(x => x.Date >= DateTime.Now.Date)
            .WithMessage("Timestamp phải từ ngày hiện tại trở đi")
            .Must(BeWeekday)
            .WithMessage("Không thể đặt lịch vào ngày cuối tuần (Thứ 7, Chủ nhật)");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Tiêu đề không được để trống")
            .MaximumLength(200).WithMessage("Tiêu đề không được vượt quá 200 ký tự");

        RuleFor(x => x.StartTime)
            .NotEmpty().WithMessage("Thời gian bắt đầu không được để trống");

        RuleFor(x => x.EndTime)
            .NotEmpty().WithMessage("Thời gian kết thúc không được để trống")
            .Must((request, endTime) => IsValidTimeRange(request.StartTime, endTime))
            .WithMessage("Thời gian kết thúc phải sau thời gian bắt đầu");

        RuleFor(x => x.ScheduleType)
            .IsInEnum().WithMessage("Loại lịch không hợp lệ")
            .WithMessage("Loại lịch không phù hợp với số giờ làm việc");
    }

    private bool BeWeekday(DateTime date)
    {
        return date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday;
    }

    private bool IsValidTimeRange(TimeSpan startTime, TimeSpan endTime)
    {
        return endTime > startTime;
    }
}