using BusinessLogicLayer.Models.Requests.GateRequest;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.GateValidator
{
    public class AssignGateBatchRequestValidator : AbstractValidator<AssignGateBatchRequest>
    {
        public AssignGateBatchRequestValidator()
        {
            RuleFor(x => x.RoomID)
                .NotEmpty().WithMessage("ID phòng là bắt buộc");

            RuleFor(x => x.InstallDate)
                .NotEmpty().WithMessage("Ngày cài đặt là bắt buộc")
                .Must(date => date.Date >= DateTime.Now.Date)
                .WithMessage("Ngày cài đặt không được là quá khứ");

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Số lượng phải lớn hơn 0")
                .LessThanOrEqualTo(100).WithMessage("Không thể phân công quá 100 cổng cùng lúc");
        }
    }
}