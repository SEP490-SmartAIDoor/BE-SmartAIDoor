using BusinessLogicLayer.Models.Requests.GateRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.GateValidator;

public class UnassignGateFromRoomValidator : AbstractValidator<UnassignGateFromRoomRequest>
{
    public UnassignGateFromRoomValidator()
    {
        RuleFor(x => x.GateId)
            .NotEmpty().WithMessage("ID cổng không được để trống");

        RuleFor(x => x.RoomId)
            .NotEmpty().WithMessage("ID phòng không được để trống");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Số lượng phải lớn hơn 0");
    }
}