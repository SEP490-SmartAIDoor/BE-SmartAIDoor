using System.Security.Claims;
using System.Text.RegularExpressions;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class GoogleSheetsService : ISheetsService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly SheetsService _sheetsService;
    private readonly IBaseRepository<Role> _roleRepository;
    private readonly IBaseRepository<ApplicationUser> _userRepository;
    private readonly DriveService _driveService;
    private readonly IConfiguration _configuration;
    private readonly GoogleCredential _credential;


    public GoogleSheetsService(IConfiguration configuration, IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
        _configuration = configuration;

        var serviceAccountFile = configuration["GoogleSheets:ServiceAccountFile"];

        _credential = GoogleCredential
            .FromFile(serviceAccountFile)
            .CreateScoped(
                SheetsService.Scope.Spreadsheets,
                DriveService.Scope.DriveReadonly
            );

        _sheetsService = new SheetsService(new BaseClientService.Initializer()
        {
            HttpClientInitializer = _credential,
            ApplicationName = "ADSFO Project"
        });

        _driveService = new DriveService(new BaseClientService.Initializer()
        {
            HttpClientInitializer = _credential,
            ApplicationName = "ADSFO Project"
        });
    }


    public async Task<BaseResponse<IList<IList<object>>>> GetSheetValuesAsync(string spreadsheetId, string range)
    {
        try
        {
            var request = _sheetsService.Spreadsheets.Values.Get(spreadsheetId, range);
            ValueRange response = await request.ExecuteAsync();
            return BaseResponse<IList<IList<object>>>.SuccessResult(response.Values);
        }
        catch (Exception ex)
        {
            return BaseResponse<IList<IList<object>>>.ErrorResult(
                "Lỗi khi đọc dữ liệu từ Google Sheet",
                new List<string> { ex.Message }
            );
        }
    }

    public async Task<BaseResponse<int?>> GetRowIndexByRequestIdAsync(string spreadsheetId, string range, int requestId)
    {
        try
        {
            var valuesResponse = await GetSheetValuesAsync(spreadsheetId, range);
            if (!valuesResponse.Success)
                return BaseResponse<int?>.ErrorResult(valuesResponse.Message, valuesResponse.Errors);

            var values = valuesResponse.Data;

            if (values == null || values.Count <= 1)
                return BaseResponse<int?>.SuccessResult(null);

            for (int i = 1; i < values.Count; i++)
            {
                var row = values[i];
                if (row.Count < 12)
                    continue;

                if (int.TryParse(row[11]?.ToString(), out var id) && id == requestId)
                {
                    return BaseResponse<int?>.SuccessResult(i);
                }
            }

            return BaseResponse<int?>.SuccessResult(null);
        }
        catch (Exception ex)
        {
            return BaseResponse<int?>.ErrorResult("Lỗi khi tìm cột thông tin.", new List<string> { ex.Message });
        }
    }

    public async Task<BaseResponse<bool>> UpdateRequestStatusAsync(string spreadsheetId, int rowIndex, string status)
    {
        try
        {
            string range = $"Enterprise!M{rowIndex + 1}";

            var valueRange = new ValueRange
            {
                Values = new List<IList<object>> { new List<object> { status } }
            };

            var updateRequest = _sheetsService.Spreadsheets.Values.Update(valueRange, spreadsheetId, range);
            updateRequest.ValueInputOption =
                SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;

            await updateRequest.ExecuteAsync();
            return BaseResponse<bool>.SuccessResult(true, "Cập nhật trạng thái thành công.");
        }
        catch (Exception ex)
        {
            return BaseResponse<bool>.ErrorResult("Lỗi khi cập nhật trạng thái trên trang tính.",
                new List<string> { ex.Message });
        }
    }

    public async Task<BaseResponse<SubscriptionRequestDto>> GetRequestByIdAsync(string spreadsheetId, string range,
        int requestId)
    {
        try
        {
            var valuesResponse = await GetSheetValuesAsync(spreadsheetId, range);
            if (!valuesResponse.Success)
                return BaseResponse<SubscriptionRequestDto>.ErrorResult(valuesResponse.Message, valuesResponse.Errors);

            var values = valuesResponse.Data;

            if (values == null || values.Count <= 1)
                return BaseResponse<SubscriptionRequestDto>.SuccessResult(null);

            for (int i = 1; i < values.Count; i++)
            {
                var row = values[i];
                if (row.Count < 12)
                    continue;

                if (int.TryParse(row[11]?.ToString(), out var id) && id == requestId)
                {
                    var dto = new SubscriptionRequestDto
                    {
                        Id = id,
                        CreatedDate = row[0]?.ToString(),
                        FullName = row[1]?.ToString(),
                        OrganizationName = row[2]?.ToString(),
                        CompanyName = row[3]?.ToString(),
                        Email = row[4]?.ToString(),
                        Address = row[5]?.ToString(),
                        PhoneNumber = row[6]?.ToString(),
                        Note = row[7]?.ToString(),
                        DeviceCount = int.TryParse(row[8]?.ToString(), out var device) ? device : 0,
                        EmployeeCount = int.TryParse(row[9]?.ToString(), out var emp) ? emp : 0,
                        DurationMonths = int.TryParse(row[10]?.ToString(), out var duration) ? duration : 0,
                        Status = row.Count >= 13 ? row[12]?.ToString() : null
                    };
                    return BaseResponse<SubscriptionRequestDto>.SuccessResult(dto);
                }
            }

            return BaseResponse<SubscriptionRequestDto>.SuccessResult(null);
        }
        catch (Exception ex)
        {
            return BaseResponse<SubscriptionRequestDto>.ErrorResult("Lỗi khi lấy trang tính.",
                new List<string> { ex.Message });
        }
    }

    public async Task<BaseResponse<List<SubscriptionRequestDto>>> GetAllRequestsAsync(string spreadsheetId,
        string range)
    {
        var result = new List<SubscriptionRequestDto>();

        try
        {
            var valuesResponse = await GetSheetValuesAsync(spreadsheetId, range);
            if (!valuesResponse.Success)
                return BaseResponse<List<SubscriptionRequestDto>>.ErrorResult(valuesResponse.Message,
                    valuesResponse.Errors);

            var values = valuesResponse.Data;

            if (values == null || values.Count <= 1)
                return BaseResponse<List<SubscriptionRequestDto>>.SuccessResult(result);

            for (int i = 1; i < values.Count; i++)
            {
                var row = values[i];
                if (row.Count < 12)
                    continue;

                int.TryParse(row[11]?.ToString(), out int id);
                int.TryParse(row[8]?.ToString(), out int deviceCount);
                int.TryParse(row[9]?.ToString(), out int employeeCount);
                int.TryParse(row[10]?.ToString(), out int durationMonths);

                var dto = new SubscriptionRequestDto
                {
                    Id = id,
                    CreatedDate = row[0]?.ToString(),
                    FullName = row[1]?.ToString(),
                    OrganizationName = row[2]?.ToString(),
                    CompanyName = row[3]?.ToString(),
                    Email = row[4]?.ToString(),
                    Address = row[5]?.ToString(),
                    PhoneNumber = row[6]?.ToString(),
                    Note = row[7]?.ToString(),
                    DeviceCount = deviceCount,
                    EmployeeCount = employeeCount,
                    DurationMonths = durationMonths,
                    Status = row.Count >= 13 ? row[12]?.ToString() : null
                };

                result.Add(dto);
            }

            return BaseResponse<List<SubscriptionRequestDto>>.SuccessResult(result);
        }
        catch (Exception ex)
        {
            return BaseResponse<List<SubscriptionRequestDto>>.ErrorResult(
                "Lỗi khi đọc danh sách trang tính.",
                new List<string> { ex.Message }
            );
        }
    }

    public async Task<BaseResponse<bool>> HasNewRowAsync(string spreadsheetId, string range)
    {
        try
        {
            var valuesResponse = await GetSheetValuesAsync(spreadsheetId, range);
            if (!valuesResponse.Success)
                return BaseResponse<bool>.ErrorResult(valuesResponse.Message, valuesResponse.Errors);

            var values = valuesResponse.Data;

            // Nếu không có dòng nào hoặc chỉ có header, trả về false
            if (values == null || values.Count <= 1)
                return BaseResponse<bool>.SuccessResult(false, "Không có dòng mới nào.");

            // Kiểm tra từng dòng (bỏ qua header)
            bool hasNewRow = false;
            for (int i = 1; i < values.Count; i++)
            {
                var row = values[i];

                // Giả sử cột Status nằm ở vị trí thứ 13 (index 12).
                // Nếu số cột trong dòng chưa đủ 13 hoặc ô Status trống, coi đó là dòng mới.
                if (row.Count < 13 || string.IsNullOrWhiteSpace(row[12]?.ToString()))
                {
                    hasNewRow = true;
                    break;
                }
            }

            var managerUser = await GetManagerUser();
            if (managerUser != null)
            {
                var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();
                var notification = new Notification
                {
                    UserId = managerUser.Id,
                    NotificationType = NotificationType.SubscriptionExpiringSoon,
                    Title = "Google Sheet",
                    Message =
                        $"Đã có người đăng kí gói dịch vụ doanh nghiệp mới check ngay",
                    CreatedDate = DateTime.UtcNow,
                    IsRead = false,
                    EndDate = DateTime.UtcNow.AddDays(7)
                };
                await notificationRepo.AddAsync(notification);
                await _unitOfWork.SaveChangesAsync();
            }

            return BaseResponse<bool>.SuccessResult(hasNewRow,
                hasNewRow ? "Có dòng mới được tạo." : "Không có dòng mới.");
        }
        catch (Exception ex)
        {
            return BaseResponse<bool>.ErrorResult("Lỗi khi kiểm tra dòng mới.", new List<string> { ex.Message });
        }
    }

    public async Task<BaseResponse<List<SupportRequestDto>>> GetAllSupportRequestsAsync(
        string spreadsheetId,
        string range)
    {
        var result = new List<SupportRequestDto>();

        try
        {
            var request = _sheetsService.Spreadsheets.Values.Get(spreadsheetId, range);
            var response = await request.ExecuteAsync();
            var values = response.Values;

            if (values == null || values.Count <= 1)
                return BaseResponse<List<SupportRequestDto>>.SuccessResult(result);

            for (int i = 1; i < values.Count; i++)
            {
                var row = values[i];

                if (row.Count < 14)
                    continue;

                // Extract fileId từ link (giữ fileId, không chuyển URL tạm thời nữa)
                var fileId = ExtractFileId(row[11]?.ToString());

                var dto = new SupportRequestDto
                {
                    CreatedDate = row[0]?.ToString(),
                    ContactName = row[1]?.ToString(),
                    Email = row[2]?.ToString(),
                    PhoneNumber = row[3]?.ToString(),
                    Organization = row[4]?.ToString(),
                    Company = row[5]?.ToString(),
                    IssueType = row[6]?.ToString(),
                    IssueDescription = row[7]?.ToString(),
                    ImpactLevel = row[8]?.ToString(),
                    SystemUsed = row[9]?.ToString(),
                    HasOccurredBefore = row[10]?.ToString(),
                    AttachmentFileId = fileId,
                    AdditionalFeedback = row[12]?.ToString()
                };

                var idValue = row[13]?.ToString();
                if (int.TryParse(idValue, out var parseId))
                {
                    dto.Id = parseId;
                }
                else
                {
                    dto.Id = null;
                }

                result.Add(dto);
            }

            return BaseResponse<List<SupportRequestDto>>.SuccessResult(result);
        }
        catch (Exception ex)
        {
            return BaseResponse<List<SupportRequestDto>>.ErrorResult(
                "Lỗi khi đọc dữ liệu từ Google Sheet",
                new List<string> { ex.Message }
            );
        }
    }


    /// <summary>
    /// Helper method: Extract file id từ link Google Drive và chuyển thành link tạm thời (signed URL).
    /// </summary>
    private async Task<string> GetTemporaryUrlFromDriveLink(string driveLink)
    {
        var fileId = ExtractFileId(driveLink);
        if (string.IsNullOrEmpty(fileId))
            return null;
        return await GenerateTemporaryFileUrlAsync(fileId);
    }

    /// <summary>
    /// Extract FileId từ link Google Drive
    /// </summary>
    private string ExtractFileId(string driveLink)
    {
        if (string.IsNullOrEmpty(driveLink)) return null;

        // 1) Trường hợp link dạng ...?id=...
        var match = Regex.Match(driveLink, @"id=([a-zA-Z0-9_-]+)");
        if (match.Success)
            return match.Groups[1].Value;

        // 2) Trường hợp link dạng .../file/d/...
        match = Regex.Match(driveLink, @"file/d/([a-zA-Z0-9_-]+)");
        if (match.Success)
            return match.Groups[1].Value;

        // Không bắt được ID
        return null;
    }

    /// <summary>
    /// Tạo Signed URL tạm thời (dùng access token) để FE load hình
    /// </summary>
    public async Task<string> GenerateTemporaryFileUrlAsync(string fileId)
    {
        var token = await _credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
        return $"https://www.googleapis.com/drive/v3/files/{fileId}?alt=media&access_token={token}";
    }

    public async Task<Stream> DownloadFileAsync(string fileId)
    {
        var request = _driveService.Files.Get(fileId);
        request.Alt = FilesResource.GetRequest.AltEnum.Media;
        return await request.ExecuteAsStreamAsync();
    }

    /// <summary>
    /// Tải file từ Google Drive và trả về chuỗi Base64
    /// </summary>
    public async Task<string> GetFileAsBase64Async(string fileId)
    {
        try
        {
            var request = _driveService.Files.Get(fileId);
            request.Alt = FilesResource.GetRequest.AltEnum.Media;

            using var stream = new MemoryStream();
            await request.DownloadAsync(stream);
            var base64 = Convert.ToBase64String(stream.ToArray());

            // Bạn có thể kiểm tra loại file tại đây nếu cần
            var file = await _driveService.Files.Get(fileId).ExecuteAsync();
            var mimeType = file.MimeType;

            return $"data:{mimeType};base64,{base64}";
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error while downloading from Google Drive: " + ex.Message);
            return null;
        }
    }

    private async Task<ApplicationUser> GetManagerUser()
    {
        try
        {
            var roleRepo = _unitOfWork.GetRepositoryByEntity<Role>();
            var userRepo = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();

            var managerRole = await roleRepo.GetQueryable()
                .FirstOrDefaultAsync(r => r.RoleName == "MANAGER");

            if (managerRole == null)
                return null;

            var managerUser = await userRepo.GetQueryable()
                .FirstOrDefaultAsync(u => u.UserRoles.Any(ur => ur.RoleID == managerRole.Id));

            return managerUser;
        }
        catch (Exception ex)
        {
            return null;
        }
    }
}