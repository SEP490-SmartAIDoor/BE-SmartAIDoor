using System.ComponentModel.DataAnnotations;

namespace BusinessLogicLayer.Models.Requests.OrderRequest;

public class OrderRequest
{
    [Required] public List<Guid> SubscriptionIDs { get; set; }
    [Required] public Guid CompanyId { get; set; }
    
    public Guid? UserID { get; set; }
}