using BusinessLogicLayer.Models.Requests.GateRequest;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.GateValidator;

public class AssignGateBatchRequestValidator : AbstractValidator<AssignGateBatchRequest>
{
    public AssignGateBatchRequestValidator()
    {
        RuleFor(x => x.RoomID)
            .NotEmpty().WithMessage("Room ID is required");

        RuleFor(x => x.InstallDate)
            .NotEmpty().WithMessage("Install date is required")
            .Must(date => date.Date >= DateTime.Now.Date)
            .WithMessage("Install date cannot be in the past");

        RuleFor(x => x.PermissionLevel)
            .Must(level => level == PermissionLevel.BASIC
                           || level == PermissionLevel.ADVANCED
                           || level == PermissionLevel.FULL
                           || level == PermissionLevel.RETRICTED)
            .WithMessage("Permission level must be either BASIC, ADVANCED, FULL, or RETRICTED");

        RuleFor(x => x.Direction)
            .Must(direction => direction == GateDirection.IN
                               || direction == GateDirection.OUT
                               || direction == GateDirection.BOTH)
            .WithMessage("Direction must be either IN, OUT, or BOTH");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than 0")
            .LessThanOrEqualTo(100).WithMessage("Cannot assign more than 100 gates at once");
    }
}