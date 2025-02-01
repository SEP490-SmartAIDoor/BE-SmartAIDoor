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

            RuleFor(x => x.TotalPrice).NotEmpty().WithMessage("Price is required");
            RuleFor(x => x.TotalPrice).GreaterThan(0).WithMessage("Price must be greater than 0");

            RuleFor(x => x.SubscriptionType).NotNull().WithMessage("Subscription type is required");
            RuleFor(x => x.SubscriptionType).IsInEnum().WithMessage("Subscription type is invalid");

            RuleFor(x => x.MaxEmployees).NotEmpty().WithMessage("Max employees is required");
            RuleFor(x => x.MaxEmployees)
                .GreaterThan(0)
                .WithMessage("Max employees must be greater than 0");

            RuleFor(x => x.MinEmployees)
                .GreaterThan(0)
                .WithMessage("Min employees must be greater than 0");
            RuleFor(x => x.MinEmployees)
                .LessThanOrEqualTo(x => x.MaxEmployees)
                .WithMessage("Min employees must be less than or equal to max employees");
            RuleFor(x => x.MinEmployees).NotEmpty().WithMessage("Min employees is required");

            RuleFor(x => x.FaceCount).NotEmpty().WithMessage("Face Count is required");
            RuleFor(x => x.FaceCount)
                .GreaterThan(0)
                .WithMessage("Face Count must be greater than 0");

            RuleFor(x => x.DurationMonths).NotEmpty().WithMessage("Duration is required");
            RuleFor(x => x.DurationMonths)
                .GreaterThan(0)
                .WithMessage("Duration must be greater than 0");

            RuleFor(x => x.Level).NotEmpty().WithMessage("Level is required");
            RuleFor(x => x.Level).GreaterThan(0).WithMessage("Level must be greater than 0");

            RuleFor(x => x.CompanyTypeID).NotNull().WithMessage("Company Type is required");
        }
    }
}
