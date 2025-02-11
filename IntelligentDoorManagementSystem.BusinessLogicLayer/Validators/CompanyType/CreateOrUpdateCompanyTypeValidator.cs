using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BusinessLogicLayer.Models.Requests.CompanyTypeRequest;
using FluentValidation;

namespace BusinessLogicLayer.Validators.CompanyType
{
    public class CreateOrUpdateCompanyTypeValidator
        : AbstractValidator<CreateOrUpdateCompanyTypeRequest>
    {
        public CreateOrUpdateCompanyTypeValidator()
        {
            RuleFor(x => x.TypeName).NotNull().WithMessage("Company type name is required.");
            RuleFor(x => x.TypeName).IsInEnum().WithMessage("Company type name is invalid.");
        }
    }
}
