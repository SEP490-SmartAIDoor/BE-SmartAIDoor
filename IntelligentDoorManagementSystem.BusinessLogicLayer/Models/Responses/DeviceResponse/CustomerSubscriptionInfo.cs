using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class CustomerSubscriptionInfo
{
    public Guid UserID { get; set; }
    public string PersonName { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public string OrganizationName { get; set; }
    public Guid OrganizationID { get; set; }
    public string CompanyName { get; set; }
    public Guid CompanyID { get; set; }
    public int TotalDevicesLimit { get; set; }
    public int CurrentAssignedDevices { get; set; }
    public Guid OrderId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public double TotalPrice { get; set; }
    public string OrderCode { get; set; }
    public int RemainingDevices => Math.Max(0, TotalDevicesLimit - CurrentAssignedDevices);
}