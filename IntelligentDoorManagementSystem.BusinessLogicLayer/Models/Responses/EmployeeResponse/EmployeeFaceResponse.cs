namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;

public class EmployeeFaceResponse
{
    public Guid? EmployeeID { get; set; }
    public string FaceImageURL { get; set; }
    public string FaceData { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
}