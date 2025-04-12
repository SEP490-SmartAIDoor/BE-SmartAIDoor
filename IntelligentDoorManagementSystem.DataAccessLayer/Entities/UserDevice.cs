using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace DataAccessLayer.Entities;

public class UserDevice : BaseEntity
{
    public Guid UserID { get; set; }
    public Guid DeviceID { get; set; }
    public int AssignedQuantity { get; set; }
    public DateTime AssignmentDate { get; set; }

    public virtual ApplicationUser User { get; set; }
    public virtual Device Device { get; set; }
}