using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;

namespace BusinessLogicLayer.Validators.Organization
{
    public class CreateOrUpdateOrganizationValidator
        : AbstractValidator<CreateOrUpdateOrganizationRequest>
    {
        public CreateOrUpdateOrganizationValidator()
        {
            RuleFor(x => x.OrganizationName)
                .NotEmpty()
                .WithMessage("Organization name is required.")
                .MaximumLength(100)
                .WithMessage("Organization name must be at most 100 characters long.");

            RuleFor(x => x.Address)
                .NotEmpty()
                .WithMessage("Address is required.")
                .MaximumLength(200)
                .WithMessage("Address must be at most 200 characters long.");

            RuleFor(x => x.Email)
                .NotEmpty()
                .WithMessage("Email is required.")
                .MaximumLength(100)
                .WithMessage("Email must be at most 100 characters long.")
                .EmailAddress()
                .WithMessage("Email is invalid.");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty()
                .WithMessage("Phone number is required.")
                .MaximumLength(20)
                .WithMessage("Phone number must be at most 20 characters long.");

            RuleFor(x => x.TaxCode)
                .NotEmpty()
                .WithMessage("Tax code is required.")
                .MaximumLength(20)
                .WithMessage("Tax code must be at most 20 characters long.");

            RuleFor(x => x.UserID).NotEmpty().WithMessage("User ID is required.");
        }
    }
}
