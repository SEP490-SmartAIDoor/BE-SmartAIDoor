namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class EmployeeFace : BaseEntity
{
    public Guid? EmployeeID { get; set; }
    public string FaceImageURL { get; set; }
    public string FaceData { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    
    public virtual ICollection<AccessLog> AccessLogs { get; set; }
    public virtual Employee Employee { get; set; }
}