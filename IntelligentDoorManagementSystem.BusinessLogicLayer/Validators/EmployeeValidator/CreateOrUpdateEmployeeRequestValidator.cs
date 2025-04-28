using System.Text.RegularExpressions;
using BusinessLogicLayer.Models.Requests;
using FluentValidation;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.EmployeeValidator;

public class CreateOrUpdateEmployeeRequestValidator : AbstractValidator<EmployeeCreateOrUpdateRequest>
{
    public CreateOrUpdateEmployeeRequestValidator()
    {
        RuleFor(x => x.CompanyId)
            .NotEmpty().WithMessage("CompanyId không được để trống.");
        RuleFor(x => x.EmployeeName)
            .NotEmpty().WithMessage("Tên nhân viên không được để trống.")
            .MaximumLength(100).WithMessage("Tên nhân viên phải có tối đa 100 ký tự.")
            .Must(BeNonAccentedVietnamese).WithMessage("Tên nhân viên không được chứa dấu tiếng Việt.");
        RuleFor(x => x.EmployeeEmail)
            .NotEmpty().WithMessage("Email không được để trống.")
            .EmailAddress().WithMessage("Email không hợp lệ.");
        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Số điện thoại không được để trống.");
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Trạng thái employee không hợp lệ.");
        RuleFor(x => x.Position)
            .IsInEnum().WithMessage("Chức vụ employee không hợp lệ.");
    }

    private bool BeNonAccentedVietnamese(string name)
    {
        if (string.IsNullOrEmpty(name))
            return true;

        string pattern =
            "[àáảãạăằắẳẵặâầấẩẫậđèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬĐÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴ]";

        return !Regex.IsMatch(name, pattern);
    }
}