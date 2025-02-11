using BusinessLogicLayer.Models.Requests.TimeSlotRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.TimeSlot;

public class UpdateTimeSlotLocationRequestValidator : AbstractValidator<UpdateTimeSlotLocationRequest>
{
    public UpdateTimeSlotLocationRequestValidator()
    {
        RuleFor(x => x.LocationID)
            .NotEmpty()
            .WithMessage("Vui lòng chọn địa điểm");

        RuleFor(x => x.DayOfWeek)
            .IsInEnum()
            .WithMessage("Ngày trong tuần không hợp lệ");

        RuleFor(x => x.StartTime)
            .NotEmpty()
            .WithMessage("Vui lòng nhập giờ bắt đầu")
            .Must((request, startTime) => startTime < request.EndTime)
            .WithMessage("Giờ bắt đầu phải nhỏ hơn giờ kết thúc");

        RuleFor(x => x.EndTime)
            .NotEmpty()
            .WithMessage("Vui lòng nhập giờ kết thúc");
    }
}