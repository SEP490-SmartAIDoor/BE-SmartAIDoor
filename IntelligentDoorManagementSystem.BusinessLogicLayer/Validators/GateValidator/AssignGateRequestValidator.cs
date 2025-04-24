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
        }
    }
}