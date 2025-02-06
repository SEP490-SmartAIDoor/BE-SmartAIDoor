using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests.GateRequest;

public class CreateOrUpdateGateRequest : BaseRequest
{
    public string GateName { get; set; }
    public double Price { get; set; }
    public string Model { get; set; }
    public GateStatus? GateStatus { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public int Quantity { get; set; }
}