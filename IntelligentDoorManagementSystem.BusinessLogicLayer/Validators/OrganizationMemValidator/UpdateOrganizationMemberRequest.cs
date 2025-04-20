using BusinessLogicLayer.Models.Requests.OrganizationMemberRequest;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Validators.OrganizationMemValidator
{
    public class UpdateOrganizationMemberValidator
        : AbstractValidator<UpdateOrganizationMemberRequest>
    {
        public UpdateOrganizationMemberValidator()
        {
            // MemberRole: bắt buộc và phải là một giá trị hợp lệ của enum
            RuleFor(x => x.MemberRole)
                .IsInEnum()
                .WithMessage("MemberRole is invalid.");
        }
    }
}
