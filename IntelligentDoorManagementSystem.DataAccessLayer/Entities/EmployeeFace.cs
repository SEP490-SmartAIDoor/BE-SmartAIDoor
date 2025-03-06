using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class EmployeeFace : BaseEntity
{
    public Guid? EmployeeID { get; set; }
    public string FaceImageURL { get; set; }
    public string? FaceData { get; set; }
    public string ImageHash { get; set; }
    public FaceQuality Quality { get; set; }
    public bool IsTrainedInModel { get; set; }
    public FaceStatus Status { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }

    public virtual ICollection<AccessLog> AccessLogs { get; set; }
    public virtual Employee Employee { get; set; }
}
