using BusinessLogicLayer.Models.Requests;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators;

public class RoomRequestValidator : AbstractValidator<RoomRequest>
{
    public RoomRequestValidator()
    {
        RuleFor(x => x.LocationID)
            .NotEmpty().WithMessage("LocationID is required.");

        RuleFor(x => x.RoomNumber)
            .NotEmpty().WithMessage("Room number is required.")
            .MaximumLength(50).WithMessage("Room number cannot exceed 50 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");

        RuleFor(x => x.RoomType)
            .IsInEnum().WithMessage("Room type must be a valid type.");

        RuleFor(x => x.Capacity)
            .GreaterThanOrEqualTo(0).WithMessage("Capacity must be a non-negative value.");

        RuleFor(x => x.Floor)
            .NotEmpty().WithMessage("Floor is required.")
            .MaximumLength(20).WithMessage("Floor cannot exceed 20 characters.");
    }
}