using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BusinessLogicLayer.Models.Requests.LocationRequest;
using FluentValidation;

namespace BusinessLogicLayer.Validators.Location
{
    public class CreateOrUpdateLocationValidator : AbstractValidator<CreateOrUpdateLocationRequest>
    {
        public CreateOrUpdateLocationValidator()
        {
            RuleFor(x => x.Address)
                .NotEmpty()
                .WithMessage("Address is required.")
                .MaximumLength(200)
                .WithMessage("Address must be at most 200 characters long.");

            RuleFor(x => x.City)
                .NotEmpty()
                .WithMessage("City is required.")
                .MaximumLength(100)
                .WithMessage("City must be at most 100 characters long.");

            RuleFor(x => x.District)
                .NotEmpty()
                .WithMessage("District is required.")
                .MaximumLength(100)
                .WithMessage("District must be at most 100 characters long.");
        }
    }
}
