using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Room : BaseEntity
{
    public Guid LocationID { get; set; }
    public string RoomNumber { get; set; }
    public string Description { get; set; }
    public RoomType RoomType { get; set; }
    public string Floor { get; set; }
    public PermissionLevel PermissionLevel { get; set; } = PermissionLevel.LOW;

    public virtual Location Location { get; set; }
    public virtual ICollection<RoomGate> RoomGates { get; set; }
}