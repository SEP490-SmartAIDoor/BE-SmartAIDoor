using FluentValidation;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Validators.Organization
{
    public class CreateOrUpdateOrganizationValidator
        : AbstractValidator<CreateOrUpdateOrganizationRequest>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreateOrUpdateOrganizationValidator(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;

            RuleFor(x => x.OrganizationName)
                .NotEmpty().WithMessage("Tên tổ chức là bắt buộc.")
                .MaximumLength(100).WithMessage("Tên tổ chức tối đa 100 ký tự.");

            RuleFor(x => x.Address)
                .NotEmpty().WithMessage("Địa chỉ là bắt buộc.")
                .MaximumLength(200).WithMessage("Địa chỉ tối đa 200 ký tự.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Vui lòng nhập email.")
                .MaximumLength(100).WithMessage("Email tối đa 100 ký tự.")
                .EmailAddress().WithMessage("Email không hợp lệ.")
                .MustAsync(BeUniqueEmail)
                .WithMessage("Email '{PropertyValue}' đã được sử dụng.");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Vui lòng nhập số điện thoại.")
                .Matches(@"^\+?\d{10,15}$")
                    .WithMessage("Số điện thoại không hợp lệ. (10–15 chữ số, có thể có '+' ở đầu)")
                .MustAsync(BeUniquePhone)
                    .WithMessage("Số điện thoại '{PropertyValue}' đã được sử dụng.");
        }

        private async Task<bool> BeUniquePhone(CreateOrUpdateOrganizationRequest req, string phone, CancellationToken ct)
        {
            return !await _unitOfWork
                .GetRepositoryByEntity<SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Organization>()
                .GetQueryable()
                .AnyAsync(o =>
                    !o.IsDeleted &&
                    o.PhoneNumber == phone &&
                    (req.Id == Guid.Empty || o.Id != req.Id),
                    ct);
        }

        private async Task<bool> BeUniqueEmail(CreateOrUpdateOrganizationRequest req, string email, CancellationToken ct)
        {
            return !await _unitOfWork
                .GetRepositoryByEntity<SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Organization>()
                .GetQueryable()
                .AnyAsync(o =>
                    !o.IsDeleted &&
                    o.Email == email &&
                    (req.Id == Guid.Empty || o.Id != req.Id),
                    ct);
        }
    }
}
