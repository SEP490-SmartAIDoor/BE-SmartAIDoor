namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Role : BaseEntity
{
    public string RoleName { get; set; }
    
    public virtual ICollection<UserRole> UserRoles { get; set; }
}