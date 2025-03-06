using DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;

public class EmployeeFaceResponse
{
    public Guid Id { get; set; }
    public string FaceImageURL { get; set; }
    public Guid EmployeeID { get; set; }
    public string FaceData { get; set; }
    public string ImageHash { get; set; }
    public FaceQuality Quality { get; set; }
    public bool IsTrainedInModel { get; set; }
    public FaceStatus Status { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public DateTime? CreatedDate { get; set; }
}