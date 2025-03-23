using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;

public class GateRoomAssignmentResponse
{
    public Guid AssignmentId { get; set; }
    public int AssignedQuantity { get; set; }
    public Guid GateId { get; set; }
    public string GateName { get; set; }
    public string GateModel { get; set; }
    public GateStatus GateStatus { get; set; }
    public int TotalAssignedDevices { get; set; } // Tổng số Device được gắn vào Gate
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; }
    public string Floor { get; set; }
    public string RoomDescription { get; set; }
    public RoomType RoomType { get; set; }
    public Guid LocationId { get; set; }
    public string LocationAddress { get; set; }
    public string City { get; set; }
    public string District { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; }
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; }
}