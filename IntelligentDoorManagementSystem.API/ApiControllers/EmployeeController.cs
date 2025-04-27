using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.EmployeeRequest;
using BusinessLogicLayer.Models.Responses.EmployeeResponse;
using BusinessLogicLayer.ServiceContracts;
using ClosedXML.Excel;
using IntelligentDoorManagementSystem.API.SignalR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeService _employeeService;
    private readonly IHubContext<AccessLogHub> _hubContext;

    public EmployeeController(IEmployeeService employeeService, IHubContext<AccessLogHub> hubContext)
    {
        _employeeService = employeeService;
        _hubContext = hubContext;
    }

    [HttpGet("company/{companyId}")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> GetEmployees(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromRoute] Guid companyId = default)
    {
        try
        {
            var response = await _employeeService.GetEmployeesByCompanyIdAsync(pageNumber, pageSize, sortBy,
                sortDirection, searchTerm, companyId);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseListResponse<EmployeeResponseModel>.ErrorResult(
                $"Error retrieving employees: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetEmployeeDetail(Guid id)
    {
        try
        {
            var response = await _employeeService.GetByIdAsync(id);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeDetailResponse>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPost]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> CreateEmployee([FromBody] EmployeeCreateOrUpdateRequest request)
    {
        try
        {
            var response = await _employeeService.CreateEmployeeAsync(request);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeDetailResponse>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> UpdateEmployee(Guid id, [FromBody] EmployeeCreateOrUpdateRequest request)
    {
        try
        {
            var response = await _employeeService.UpdateEmployeeAsync(id, request);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeDetailResponse>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> DeleteEmployee(Guid id)
    {
        try
        {
            var response = await _employeeService.DeleteEmployeeAsync(id);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<string>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPost("check-access")]
    public async Task<IActionResult> CheckEmployeeAccess([FromBody] EmployeeAccessRequest request)
    {
        try
        {
            var response =
                await _employeeService.CheckEmployeeAccessAsync(request.EmployeeId, request.GateId, request.AccessType);

            if (!response.Success)
            {
                // In this case, we still return 200 OK but with success=false since we want to include
                // detailed information about why access was denied
                return Ok(response);
            }

            if (response.Success)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveAccessLog", response.Data.AccessLog);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeAccessResponse>.ErrorResult(
                $"Error checking employee access: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPost("import")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> ImportEmployees([FromForm] EmployeeImportRequest request)
    {
        try
        {
            if (request.ExcelFile == null || request.ExcelFile.Length == 0)
            {
                return BadRequest(BaseResponse<EmployeeImportResponse>.ErrorResult(
                    "Không tìm thấy file Excel hoặc file rỗng"
                ));
            }

            string fileExtension = Path.GetExtension(request.ExcelFile.FileName).ToLower();
            if (fileExtension != ".xlsx" && fileExtension != ".xls")
            {
                return BadRequest(BaseResponse<EmployeeImportResponse>.ErrorResult(
                    "File phải có định dạng Excel (.xlsx hoặc .xls)"
                ));
            }

            if (request.ExcelFile.Length > 10 * 1024 * 1024)
            {
                return BadRequest(BaseResponse<EmployeeImportResponse>.ErrorResult(
                    "Kích thước file vượt quá giới hạn cho phép (10MB)"
                ));
            }

            var response = await _employeeService.ImportEmployeesFromExcelAsync(request);
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<EmployeeImportResponse>.ErrorResult(
                $"Lỗi nhập dữ liệu: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpGet("template")]
    [Authorize(Roles = "CUSTOMER")]
    public IActionResult DownloadEmployeeImportTemplate()
    {
        try
        {
            using var workbook = new XLWorkbook();

            var worksheet = workbook.Worksheets.Add("Employee_Template");

            worksheet.Cell(1, 1).Value = "Tên Nhân Viên";
            worksheet.Cell(1, 2).Value = "Email";
            worksheet.Cell(1, 3).Value = "Số Điện Thoại";
            worksheet.Cell(1, 4).Value = "Chức Vụ";
            worksheet.Cell(1, 5).Value = "Trạng Thái";

            var headerRange = worksheet.Range(1, 1, 1, 5);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.Black;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            headerRange.Style.Border.OutsideBorderColor = XLColor.Black;

            var positions = Enum.GetNames(typeof(EmployeePosition));
            var positionValidation = worksheet.Range(2, 4, 100, 4).CreateDataValidation();
            var positionsString = string.Join(",", positions);
            positionValidation.List(positionsString, true);

            var statuses = Enum.GetNames(typeof(EmployeeStatus));
            var statusValidation = worksheet.Range(2, 5, 100, 5).CreateDataValidation();
            var statusesString = string.Join(",", statuses);
            statusValidation.List(statusesString, true);

            worksheet.Cell(2, 1).Value = "Nguyễn Văn A";
            worksheet.Cell(2, 2).Value = "nguyenvana@example.com";
            worksheet.Cell(2, 3).Value = "0912345678";
            worksheet.Cell(2, 4).Value = "MANAGER";
            worksheet.Cell(2, 5).Value = "ACTIVE";

            worksheet.Cell(3, 1).Value = "Trần Thị B";
            worksheet.Cell(3, 2).Value = "tranthib@example.com";
            worksheet.Cell(3, 3).Value = "0923456789";
            worksheet.Cell(3, 4).Value = "OFFICER";
            worksheet.Cell(3, 5).Value = "ACTIVE";

            worksheet.Range(2, 1, 3, 5).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            worksheet.Range(2, 1, 3, 5).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            worksheet.Range(2, 1, 3, 5).Style.Border.OutsideBorderColor = XLColor.Black;
            worksheet.Range(2, 1, 3, 5).Style.Border.InsideBorderColor = XLColor.Gray;

            worksheet.Columns().AdjustToContents();

            var guideSheet = workbook.Worksheets.Add("Hướng_Dẫn");

            guideSheet.Cell(1, 1).Value = "HƯỚNG DẪN NHẬP LIỆU";
            guideSheet.Cell(1, 1).Style.Font.Bold = true;
            guideSheet.Cell(1, 1).Style.Font.FontSize = 16;
            guideSheet.Cell(1, 1).Style.Font.FontColor = XLColor.Black;
            guideSheet.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            guideSheet.Range(1, 1, 1, 2).Merge();

            guideSheet.Cell(3, 1).Value = "1. Tên Nhân Viên:";
            guideSheet.Cell(3, 2).Value = "Họ tên đầy đủ";

            guideSheet.Cell(4, 1).Value = "2. Email:";
            guideSheet.Cell(4, 2).Value = "Địa chỉ email duy nhất, không trùng lặp";

            guideSheet.Cell(5, 1).Value = "3. Số Điện Thoại:";
            guideSheet.Cell(5, 2).Value = "Định dạng 10 số";

            guideSheet.Cell(6, 1).Value = "4. Chức Vụ:";
            guideSheet.Cell(6, 2).Value = "Chọn từ danh sách dropdown";

            guideSheet.Cell(7, 1).Value = "5. Trạng Thái:";
            guideSheet.Cell(7, 2).Value = "Chọn từ danh sách dropdown";

            var instructionRange = guideSheet.Range(3, 1, 7, 1);
            instructionRange.Style.Font.Bold = true;
            instructionRange.Style.Font.FontColor = XLColor.Black;

            var basicGuideRange = guideSheet.Range(3, 1, 7, 2);
            basicGuideRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            basicGuideRange.Style.Border.OutsideBorderColor = XLColor.Black;

            guideSheet.Cell(9, 1).Value = "BẢNG THAM KHẢO CHỨC VỤ";
            guideSheet.Cell(9, 1).Style.Font.Bold = true;
            guideSheet.Cell(9, 1).Style.Font.FontSize = 12;
            guideSheet.Cell(9, 1).Style.Font.FontColor = XLColor.Black;
            guideSheet.Cell(9, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            guideSheet.Range(9, 1, 9, 2).Merge();

            guideSheet.Cell(10, 1).Value = "Giá Trị";
            guideSheet.Cell(10, 2).Value = "Mô Tả";
            guideSheet.Range(10, 1, 10, 2).Style.Font.Bold = true;
            guideSheet.Range(10, 1, 10, 2).Style.Font.FontColor = XLColor.Black;
            guideSheet.Range(10, 1, 10, 2).Style.Fill.BackgroundColor = XLColor.LightGray;
            guideSheet.Range(10, 1, 10, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            guideSheet.Cell(11, 1).Value = "MANAGER";
            guideSheet.Cell(11, 2).Value = "Quản lý";

            guideSheet.Cell(12, 1).Value = "OFFICER";
            guideSheet.Cell(12, 2).Value = "Nhân viên";

            guideSheet.Cell(13, 1).Value = "DIRECTOR";
            guideSheet.Cell(13, 2).Value = "Giám đốc";

            var positionTableRange = guideSheet.Range(10, 1, 13, 2);
            positionTableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            positionTableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            positionTableRange.Style.Border.OutsideBorderColor = XLColor.Black;
            positionTableRange.Style.Border.InsideBorderColor = XLColor.Gray;

            guideSheet.Cell(15, 1).Value = "BẢNG THAM KHẢO TRẠNG THÁI";
            guideSheet.Cell(15, 1).Style.Font.Bold = true;
            guideSheet.Cell(15, 1).Style.Font.FontSize = 12;
            guideSheet.Cell(15, 1).Style.Font.FontColor = XLColor.Black;
            guideSheet.Cell(15, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            guideSheet.Range(15, 1, 15, 2).Merge();

            guideSheet.Cell(16, 1).Value = "Giá Trị";
            guideSheet.Cell(16, 2).Value = "Mô Tả";
            guideSheet.Range(16, 1, 16, 2).Style.Font.Bold = true;
            guideSheet.Range(16, 1, 16, 2).Style.Font.FontColor = XLColor.Black;
            guideSheet.Range(16, 1, 16, 2).Style.Fill.BackgroundColor = XLColor.LightGray;
            guideSheet.Range(16, 1, 16, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            guideSheet.Cell(17, 1).Value = "ACTIVE";
            guideSheet.Cell(17, 2).Value = "Nhân viên đang làm việc";

            guideSheet.Cell(18, 1).Value = "INACTIVE";
            guideSheet.Cell(18, 2).Value = "Nhân viên đã nghỉ việc hoặc hết hợp đồng";

            guideSheet.Cell(19, 1).Value = "SUSPENDED";
            guideSheet.Cell(19, 2).Value = "Nhân viên bị đình chỉ công việc tạm thời";

            var statusTableRange = guideSheet.Range(16, 1, 19, 2);
            statusTableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            statusTableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            statusTableRange.Style.Border.OutsideBorderColor = XLColor.Black;
            statusTableRange.Style.Border.InsideBorderColor = XLColor.Gray;

            guideSheet.Cell(21, 1).Value = "LƯU Ý QUAN TRỌNG";
            guideSheet.Cell(21, 1).Style.Font.Bold = true;
            guideSheet.Cell(21, 1).Style.Font.FontColor = XLColor.Black;
            guideSheet.Cell(21, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            guideSheet.Range(21, 1, 21, 2).Merge();

            guideSheet.Cell(22, 1).Value = "- Các cột có tiêu đề màu xám là bắt buộc phải nhập";
            guideSheet.Range(22, 1, 22, 2).Merge();

            guideSheet.Cell(23, 1).Value = "- Địa chỉ email phải là duy nhất và định dạng đúng";
            guideSheet.Range(23, 1, 23, 2).Merge();

            guideSheet.Cell(24, 1).Value = "- Số điện thoại phải đúng 10 số";
            guideSheet.Range(24, 1, 24, 2).Merge();

            var notesRange = guideSheet.Range(22, 1, 24, 2);
            notesRange.Style.Font.Italic = true;

            var notesWithHeaderRange = guideSheet.Range(22, 1, 24, 2);
            notesWithHeaderRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            notesWithHeaderRange.Style.Border.OutsideBorderColor = XLColor.Black;

            guideSheet.Columns().AdjustToContents();
            guideSheet.Column(1).Width = 25;
            guideSheet.Column(2).Width = 50;

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "Employee_Import_Template.xlsx");
        }
        catch (Exception ex)
        {
            return BadRequest($"Lỗi tạo template: {ex.Message}");
        }
    }
}