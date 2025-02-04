using System.ComponentModel.DataAnnotations;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Momo;

public class MomoInfoModel
{
    [Key]
    public Guid Id { get; set; }
    public string OrderId { get; set; }
    public string OrderInfo { get; set; }
    public string PersonName { get; set; }
    public decimal Amount { get; set; }
    public DateTime DatePaid { get; set; }
}