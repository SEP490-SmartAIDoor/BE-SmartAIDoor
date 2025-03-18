namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public record CustomerDeviceLimitResponse(
    int TotalDevicesInSubscription,   // Tổng số thiết bị trong gói đăng ký
    int AssignedDevices,              // Số thiết bị đã được phân công
    int RemainingDevices,              // Số thiết bị còn lại có thể phân công
    Guid DeviceID,
    string DeviceName,
    string Model
);