using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests;

public class RoomRequest
{
    public Guid CompanyID { get; set; } 
    public string RoomNumber { get; set; }
    public string Description { get; set; }
    public RoomType RoomType { get; set; }
    public int Capacity { get; set; }
    public string Floor { get; set; }
}