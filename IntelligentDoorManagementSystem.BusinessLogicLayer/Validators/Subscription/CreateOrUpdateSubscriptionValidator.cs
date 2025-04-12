using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;

namespace BusinessLogicLayer.Validators.Subscription
{
    public class CreateOrUpdateSubscriptionValidator
        : AbstractValidator<CreateOrUpdateSubscriptionRequest>
    {
        public CreateOrUpdateSubscriptionValidator()
        {
            RuleFor(x => x.SubscriptionName).NotEmpty().WithMessage("Name is required");
            RuleFor(x => x.SubscriptionName)
                .MaximumLength(200)
                .WithMessage("Name can not be longer than 200 characters");
            RuleFor(x => x.SubscriptionName)
                .MinimumLength(3)
                .WithMessage("Name can not be shorter than 3 characters");
            RuleFor(x => x.SubscriptionType).IsInEnum().WithMessage("Subscription type is invalid");
            RuleFor(x => x.CompanyTypeID).NotNull().WithMessage("Company Type is required");
        }
    }
}