using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;

public class RoomResponse
{
    public Guid Id { get; set; }
    public Guid LocationID { get; set; }
    public Guid CompanyID { get; set; }
    public Guid OrganizationID { get; set; }
    public string CompanyName { get; set; }
    public string OrganizationName { get; set; }
    public string RoomNumber { get; set; }
    public string Description { get; set; }
    public RoomType RoomType { get; set; }
    public PermissionLevel PermissionLevel { get; set; }
    public string Floor { get; set; }
}