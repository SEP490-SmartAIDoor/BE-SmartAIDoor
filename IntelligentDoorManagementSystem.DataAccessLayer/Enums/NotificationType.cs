namespace DataAccessLayer.Enums;

public enum NotificationType
{
    SubscriptionExpiringSoon,
    SubscriptionExpired,
    General,
    NewSheetRow,
    TrainingSuccess,        // Khi đào tạo thành công
    TrainingPartialSuccess, // Khi đào tạo thành công một phần
    TrainingFailed,         // Khi đào tạo thất bại
    ModelDeployed,          // Khi model được triển khai
    FaceApproved,           // Khi khuôn mặt được phê duyệt
    FaceRejected            // Khi khuôn mặt bị từ chối
}