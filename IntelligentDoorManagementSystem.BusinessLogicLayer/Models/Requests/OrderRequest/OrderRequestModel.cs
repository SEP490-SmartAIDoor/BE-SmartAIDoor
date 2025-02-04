using System.ComponentModel.DataAnnotations;

namespace BusinessLogicLayer.Models.Requests.OrderRequest;

public class OrderRequestModel
{
    [Required]
    public Guid UserID { get; set; }

    [Required]
    public Guid SubscriptionID { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "TotalPrice must be greater than 0")]
    public double TotalPrice { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "TotalEmployees cannot be negative")]
    public int TotalEmployees { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "TotalDevices cannot be negative")]
    public int TotalDevices { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "BasePrice must be greater than 0")]
    public double BasePrice { get; set; }

    [Required]
    public string OrderType { get; set; }
    

    public int AddonQuantity { get; set; }
}