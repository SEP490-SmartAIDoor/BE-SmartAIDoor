using BusinessLogicLayer.Models.Requests.OrganizationMemberRequest;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Validators.OrganizationMemValidator
{
    public class CreateOrganizationMemberValidator
       : AbstractValidator<CreateOrganizationMemberRequest>
    {
        public CreateOrganizationMemberValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Invalid email format.");

            RuleFor(x => x.OrganizationId)
                .NotEmpty().WithMessage("OrganizationId is required.")
                .Must(id => id != Guid.Empty).WithMessage("OrganizationId must be a valid GUID.");

            RuleFor(x => x.MemberRole)
                .IsInEnum()
                .WithMessage("MemberRole is invalid.");
        }
    }
}
