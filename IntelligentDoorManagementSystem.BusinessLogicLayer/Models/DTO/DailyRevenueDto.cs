namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

public class DailyRevenueDto
{
    public DateTime Date { get; set; }
    public double TotalRevenue { get; set; }
    public double ChangePercent { get; set; }
}