using BusinessLogicLayer.Models.Requests;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators;

public class RoomRequestValidator : AbstractValidator<RoomRequest>
{
    public RoomRequestValidator()
    {
        RuleFor(x => x.CompanyID)
            .NotEmpty().WithMessage("CompanyID là bắt buộc.");

        RuleFor(x => x.RoomNumber)
            .NotEmpty().WithMessage("Số phòng là bắt buộc.")
            .MaximumLength(50).WithMessage("Số phòng không được vượt quá 50 ký tự.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Mô tả không được vượt quá 500 ký tự.");

        RuleFor(x => x.RoomType)
            .IsInEnum().WithMessage("Loại phòng phải là một loại hợp lệ.");

        RuleFor(x => x.Capacity)
            .GreaterThanOrEqualTo(0).WithMessage("Sức chứa phải là giá trị không âm.");

        RuleFor(x => x.Floor)
            .NotEmpty().WithMessage("Tầng là bắt buộc.")
            .MaximumLength(20).WithMessage("Tầng không được vượt quá 20 ký tự.");
    }
}