using BusinessLogicLayer.ServiceContracts;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Services;

using Microsoft.EntityFrameworkCore;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext  _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardOverviewDto> GetDashboardOverviewAsync()
    {
        // 1) Doanh thu hàng tháng
        var monthlyRevenue = await _context.Payments
            .Where(p => p.Status == PaymentStatus.COMPLETED && p.CreatedDate.HasValue)
            .GroupBy(p => new { Year = p.CreatedDate.Value.Year, Month = p.CreatedDate.Value.Month })
            .Select(g => new MonthlyRevenueDto {
                Year = g.Key.Year,
                Month = g.Key.Month,
                TotalRevenue = g.Sum(x => x.Amount)
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToListAsync();

        // 2) Doanh thu theo ngày và tính % thay đổi
        var dailyRevenues = await _context.Payments
            .Where(p => p.Status == PaymentStatus.COMPLETED && p.CreatedDate.HasValue)
            .GroupBy(p => p.CreatedDate.Value.Date)
            .Select(g => new {
                Date = g.Key,
                TotalRevenue = g.Sum(x => x.Amount)
            })
            .OrderBy(x => x.Date)
            .ToListAsync();

        var dailyRevenueDtos = new List<DailyRevenueDto>();
        for (int i = 0; i < dailyRevenues.Count; i++)
        {
            var current = dailyRevenues[i];
            double changePercent = 0;
            if (i > 0 && dailyRevenues[i - 1].TotalRevenue > 0)
            {
                var previous = dailyRevenues[i - 1];
                changePercent = ((current.TotalRevenue - previous.TotalRevenue) / previous.TotalRevenue) * 100;
            }
            dailyRevenueDtos.Add(new DailyRevenueDto {
                Date = current.Date,
                TotalRevenue = current.TotalRevenue,
                ChangePercent = changePercent
            });
        }

        // 3) Số lượng tổ chức đang sử dụng gói dịch vụ
        var activeOrganizationsCount = await _context.Organizations
            .Where(o => o.Companies.Any(c => c.Orders.Any(order => order.OrderStatus == OrderStatus.COMPLETED)))
            .CountAsync();

        // 4) Số lượng thiết bị
        var totalDevices = await _context.Devices.CountAsync();
        var assignedDevicesCount = await _context.DeviceAssignments
            .Select(da => da.Id)
            .Distinct()
            .CountAsync();

        // 5) Tổng số công ty
        var totalCompanies = await _context.Companies.CountAsync();

        // 6) Tính % mua của các gói Subscription thông qua bảng OrderSubscriptions
        var subscriptionGroups = await _context.OrderSubscription
            .Include(os => os.Subscription)
            .GroupBy(os => new { os.SubscriptionId, os.Subscription.SubscriptionName })
            .Select(g => new {
                SubscriptionId = g.Key.SubscriptionId,
                SubscriptionName = g.Key.SubscriptionName,
                PurchaseCount = g.Count()
            })
            .ToListAsync();

        int totalPurchaseCount = subscriptionGroups.Sum(x => x.PurchaseCount);

        var subscriptionPurchasePercentages = subscriptionGroups
            .Select(x => new SubscriptionPurchasePercentageDto
            {
                SubscriptionId = x.SubscriptionId,
                SubscriptionName = x.SubscriptionName,
                PurchaseCount = x.PurchaseCount,
                PurchasePercentage = totalPurchaseCount > 0 ? ((double)x.PurchaseCount / totalPurchaseCount) * 100 : 0
            })
            .ToList();

        // 7) Gộp tất cả dữ liệu vào DTO
        var result = new DashboardOverviewDto
        {
            MonthlyRevenue = monthlyRevenue,
            DailyRevenue = dailyRevenueDtos,
            ActiveOrganizations = activeOrganizationsCount,
            TotalDevices = totalDevices,
            AssignedDevices = assignedDevicesCount,
            TotalCompanies = totalCompanies,
            SubscriptionPurchasePercentages = subscriptionPurchasePercentages
        };

        return result;
    }
}
