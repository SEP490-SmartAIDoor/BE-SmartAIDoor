using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class SupportTicket : BaseEntity
{
    public Guid UserID { get; set; }
    public Guid GateID { get; set; }
    public TicketType TicketType { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    
    public virtual Gate Gate { get; set; }
    public virtual ApplicationUser ApplicationUser { get; set; }
}