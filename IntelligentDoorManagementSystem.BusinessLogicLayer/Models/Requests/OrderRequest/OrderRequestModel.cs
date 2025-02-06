using System.ComponentModel.DataAnnotations;

namespace BusinessLogicLayer.Models.Requests.OrderRequest;

public class OrderRequestModel
{
    [Required] public List<Guid> SubscriptionIDs { get; set; }
}