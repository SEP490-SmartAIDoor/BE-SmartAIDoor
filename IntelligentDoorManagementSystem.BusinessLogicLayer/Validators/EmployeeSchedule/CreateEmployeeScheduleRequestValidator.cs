using BusinessLogicLayer.Models.Requests;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.EmployeeSchedule;

public class CreateEmployeeScheduleRequestValidator : AbstractValidator<CreateEmployeeScheduleRequest>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateEmployeeScheduleRequestValidator(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;

        RuleFor(x => x.EmployeeID)
            .NotEmpty().WithMessage("EmployeeID không được để trống");

        RuleFor(x => x.Timestamp)
            .NotEmpty().WithMessage("Timestamp không được để trống")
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
            .IsInEnum().WithMessage("Loại lịch không hợp lệ");

        // Kiểm tra trùng lịch trong ngày
        RuleFor(x => x)
            .MustAsync(ValidateUniqueDailySchedule)
            .WithMessage("Nhân viên đã có lịch làm việc vào ngày này");

        // Kiểm tra StartDate và EndDate nếu có
        When(x => x.StartDate.HasValue && x.EndDate.HasValue, () =>
        {
            RuleFor(x => x.StartDate)
                .LessThanOrEqualTo(x => x.EndDate)
                .WithMessage("Ngày bắt đầu phải trước hoặc bằng ngày kết thúc");

            RuleFor(x => x.Timestamp)
                .Must((request, timestamp) => 
                    timestamp.Date >= request.StartDate!.Value.Date && 
                    timestamp.Date <= request.EndDate!.Value.Date)
                .WithMessage((request, _) => 
                    $"Ngày làm việc phải nằm trong khoảng từ {request.StartDate!.Value:dd/MM/yyyy} đến {request.EndDate!.Value:dd/MM/yyyy}");
        });
    }

    private async Task<bool> ValidateUniqueDailySchedule(CreateEmployeeScheduleRequest request, CancellationToken cancellationToken)
    {
        var existingSchedule = await _unitOfWork.GetRepositoryByEntity<DataAccessLayer.Entities.EmployeeSchedule>()
            .GetQueryable()
            .FirstOrDefaultAsync(s => 
                s.EmployeeID == request.EmployeeID && 
                s.Timestamp.Date == request.Timestamp.Date && 
                !s.IsDeleted,
                cancellationToken);

        return existingSchedule == null;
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