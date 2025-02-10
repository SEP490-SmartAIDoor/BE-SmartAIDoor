namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

public class SupportTicketResponse
{
    public Guid Id { get; set; }
    public Guid GateID { get; set; }
    public string TicketType { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}