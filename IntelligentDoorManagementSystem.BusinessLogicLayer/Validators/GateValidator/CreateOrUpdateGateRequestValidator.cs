using BusinessLogicLayer.Models.Requests.GateRequest;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.GateValidator
{
    public class CreateOrUpdateGateRequestValidator : AbstractValidator<CreateOrUpdateGateRequest>
    {
        public CreateOrUpdateGateRequestValidator()
        {
            RuleFor(x => x.GateName)
                .NotEmpty().WithMessage("Tên cổng là bắt buộc")
                .MaximumLength(100).WithMessage("Tên cổng không được vượt quá 100 ký tự")
                .Matches("^[a-zA-Z0-9 -_]*$")
                .WithMessage("Tên cổng chỉ được chứa chữ cái, số, khoảng trắng, dấu gạch ngang và dấu gạch dưới");

            RuleFor(x => x.Price)
                .GreaterThanOrEqualTo(0).WithMessage("Giá phải lớn hơn hoặc bằng 0");

            RuleFor(x => x.Model)
                .NotEmpty().WithMessage("Model là bắt buộc")
                .MaximumLength(50).WithMessage("Model không được vượt quá 50 ký tự");

            When(x => x.GateStatus.HasValue, () =>
            {
                RuleFor(x => x.GateStatus)
                    .IsInEnum().WithMessage("Trạng thái cổng không hợp lệ");
            });

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Số lượng phải lớn hơn 0")
                .LessThanOrEqualTo(1000).WithMessage("Số lượng không được vượt quá 1000 đơn vị");
        }
    }
}