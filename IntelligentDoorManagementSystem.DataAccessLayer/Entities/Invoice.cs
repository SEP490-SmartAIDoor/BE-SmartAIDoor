using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Invoice : BaseEntity
{
    public Guid OrderID { get; set; }
    public string InvoiceCode { get; set; }
    public string Description { get; set; }
    public DateTime InvoiceDate { get; set; }
    public string PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; } // ✅ Thêm trạng thái thanh toán
    public OrderStatus OrderStatus { get; set; } // ✅ Thêm trạng thái đơn hàng
    public string OrderCode { get; set; } // ✅ Thêm mã đơn hàng
    public int TotalMaxEmployees { get; set; } // ✅ Tổng nhân viên tối đa
    public int TotalDevices { get; set; } // ✅ Tổng số thiết bị
    public double TotalPrice { get; set; }
    public virtual Order Order { get; set; }
}
