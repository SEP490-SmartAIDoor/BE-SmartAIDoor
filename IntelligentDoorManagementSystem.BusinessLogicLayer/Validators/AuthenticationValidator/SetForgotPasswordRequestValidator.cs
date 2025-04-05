using FluentValidation;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.Authentication
{
    public class SetForgotPasswordRequestValidator : AbstractValidator<SetForgotPasswordRequest>
    {
        public SetForgotPasswordRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email không được để trống.")
                .EmailAddress().WithMessage("Email không hợp lệ.");

            RuleFor(x => x.OTP)
                .NotEmpty().WithMessage("Mã OTP không được để trống.");

            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage("Mật khẩu mới không được để trống.")
                .MinimumLength(6).WithMessage("Mật khẩu mới phải có ít nhất 6 ký tự.");

            RuleFor(x => x.ConfirmPassword)
                .NotEmpty().WithMessage("Xác nhận mật khẩu không được để trống.")
                .Equal(x => x.NewPassword)
                .WithMessage("Mật khẩu mới và xác nhận mật khẩu không khớp.");
        }
    }
}