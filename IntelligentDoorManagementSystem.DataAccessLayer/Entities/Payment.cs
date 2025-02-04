using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Payment : BaseEntity
{
    public decimal Amount { get; set; }
    public Guid UserID { get; set; }
    public Guid OrderId { get; set; }
    public PaymentStatus Status { get; set; }    

    public virtual Order Order { get; set; }
    public virtual ApplicationUser ApplicationUser { get; set; }
}
