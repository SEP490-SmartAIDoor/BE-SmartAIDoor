namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class UserRole : BaseEntity
{
    public Guid RoleID { get; set; }
    public Guid UserID { get; set; }
    
    public virtual ApplicationUser User { get; set; }
    public virtual Role Role { get; set; }
}