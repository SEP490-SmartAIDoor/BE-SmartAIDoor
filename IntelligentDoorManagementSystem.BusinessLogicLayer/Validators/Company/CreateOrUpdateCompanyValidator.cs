using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BusinessLogicLayer.Models.Requests.CompanyRequest;
using BusinessLogicLayer.Validators.Location;
using FluentValidation;

namespace BusinessLogicLayer.Validators.Company
{
    public class CreateOrUpdateCompanyValidator : AbstractValidator<CreateOrUpdateCompanyRequest>
    {
        public CreateOrUpdateCompanyValidator()
        {
            RuleFor(x => x.CompanyName)
                .NotEmpty()
                .WithMessage("Company name is required.")
                .MaximumLength(100)
                .WithMessage("Company name must be at most 100 characters long.");

            RuleFor(x => x.OrganizationID)
                .NotEmpty()
                .NotNull()
                .WithMessage("Organization ID is required.");

            RuleFor(x => x.CompanyTypeID)
                .NotEmpty()
                .NotNull()
                .WithMessage("Company type ID is required.");

            RuleFor(x => x.Location).SetValidator(new CreateOrUpdateLocationValidator());
        }
    }
}
