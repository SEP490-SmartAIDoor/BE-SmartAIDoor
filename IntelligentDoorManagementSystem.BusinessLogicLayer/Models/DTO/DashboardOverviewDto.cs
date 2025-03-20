namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

public class DashboardOverviewDto
{
    public List<MonthlyRevenueDto> MonthlyRevenue { get; set; }
    public List<DailyRevenueDto> DailyRevenue { get; set; }
    public int ActiveOrganizations { get; set; }
    public int TotalDevices { get; set; }
    public int AssignedDevices { get; set; }
    public int TotalCompanies { get; set; }
    public List<SubscriptionPurchasePercentageDto> SubscriptionPurchasePercentages { get; set; }
    public List<WeeklyRevenueDto> WeeklyRevenue { get; set; }
    public List<OrderDto> RecentOrders { get; set; }
}
