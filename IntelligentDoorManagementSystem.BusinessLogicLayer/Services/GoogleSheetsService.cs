using BusinessLogicLayer.ServiceContracts;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Microsoft.Extensions.Configuration;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

namespace BusinessLogicLayer.Services;

public class GoogleSheetsService : ISheetsService
{
    private readonly SheetsService _sheetsService;

    public GoogleSheetsService(IConfiguration configuration)
    {
        // Lấy đường dẫn file JSON credentials từ cấu hình
        var serviceAccountFile = configuration["GoogleSheets:ServiceAccountFile"];

        // Tạo GoogleCredential từ file JSON và chỉ định phạm vi cần thiết.
        // Nếu bạn chỉ cần đọc dữ liệu: sử dụng SheetsService.Scope.SpreadsheetsReadonly.
        // Nếu cần ghi dữ liệu: sử dụng SheetsService.Scope.Spreadsheets.
        GoogleCredential credential = GoogleCredential
            .FromFile(serviceAccountFile)
            .CreateScoped(SheetsService.Scope.Spreadsheets);

        // Khởi tạo SheetsService với credentials vừa tạo.
        _sheetsService = new SheetsService(new BaseClientService.Initializer()
        {
            HttpClientInitializer = credential,
            ApplicationName = "ADSFO Project" // Đặt tên ứng dụng của bạn
        });
    }

    public async Task<IList<IList<object>>> GetSheetValuesAsync(string spreadsheetId, string range)
    {
        var request = _sheetsService.Spreadsheets.Values.Get(spreadsheetId, range);
        ValueRange response = await request.ExecuteAsync();
        return response.Values;
    }

    public async Task<int?> GetRowIndexByRequestIdAsync(string spreadsheetId, string range, int requestId)
    {
        var values = await GetSheetValuesAsync(spreadsheetId, range);

        if (values == null || values.Count <= 1)
            return null;

        for (int i = 1; i < values.Count; i++) // bỏ header
        {
            var row = values[i];
            if (row.Count < 12)
                continue;

            if (int.TryParse(row[11]?.ToString(), out var id) && id == requestId)
            {
                return i;
            }
        }

        return null;
    }

    public async Task UpdateRequestStatusAsync(string spreadsheetId, int rowIndex, string status)
    {
        // Chỗ này giả sử cột Status nằm ở cột M (thứ 13) → cột M
        string range = $"Sheet1!M{rowIndex + 1}"; // rowIndex bắt đầu từ 0 nên +1

        var valueRange = new ValueRange
        {
            Values = new List<IList<object>> { new List<object> { status } }
        };

        var updateRequest = _sheetsService.Spreadsheets.Values.Update(valueRange, spreadsheetId, range);
        updateRequest.ValueInputOption =
            SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;

        await updateRequest.ExecuteAsync();
    }

    public async Task<SubscriptionRequestDto> GetRequestByIdAsync(string spreadsheetId, string range, int requestId)
    {
        var values = await GetSheetValuesAsync(spreadsheetId, range);

        if (values == null || values.Count <= 1)
            return null;

        for (int i = 1; i < values.Count; i++) // bỏ header
        {
            var row = values[i];

            // Kiểm tra cột ID (cột 11, index = 11)
            if (row.Count < 12) // có 12 cột
                continue;

            if (int.TryParse(row[11]?.ToString(), out var id) && id == requestId)
            {
                return new SubscriptionRequestDto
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
            }
        }

        return null;
    }

    public async Task<List<SubscriptionRequestDto>> GetAllRequestsAsync(string spreadsheetId, string range)
    {
        var result = new List<SubscriptionRequestDto>();

        try
        {
            // Lấy dữ liệu từ Google Sheet
            var values = await GetSheetValuesAsync(spreadsheetId, range);

            // Kiểm tra dữ liệu
            if (values == null || values.Count <= 1)
                return result;

            // Bỏ qua header (hàng đầu tiên)
            for (int i = 1; i < values.Count; i++)
            {
                var row = values[i];

                // Kiểm tra đủ 12 cột
                if (row.Count < 12)
                    continue;

                // Parse dữ liệu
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
        }
        catch (Exception ex)
        {
            // Nếu muốn log lỗi
            Console.WriteLine($"Lỗi khi đọc Google Sheet: {ex.Message}");
            // Có thể throw lại nếu muốn xử lý ở tầng trên
            throw;
        }

        return result;
    }
}