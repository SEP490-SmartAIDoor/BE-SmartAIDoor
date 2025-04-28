using System.Text.Json;
using BusinessLogicLayer.ServiceContracts;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using StackExchange.Redis;

namespace BusinessLogicLayer.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConnectionMultiplexer _redis;

        public DashboardService(IUnitOfWork unitOfWork, IConnectionMultiplexer redis)
        {
            _unitOfWork = unitOfWork;
            _redis = redis;
        }

        public async Task<BaseResponse<DashboardOverviewDto>> GetDashboardOverviewAsync()
        {
            try
            {
                // Check if the dashboard data is already in the Redis cache
                var redisDb = _redis.GetDatabase();
                var cachedData = await redisDb.StringGetAsync("DashboardOverview");

                if (!cachedData.IsNullOrEmpty)
                {
                    // If data exists in cache, return it
                    var cachedResponse = JsonSerializer.Deserialize<BaseResponse<DashboardOverviewDto>>(cachedData);
                    return cachedResponse;
                }

                // 1) Doanh thu hàng tháng
                var monthlyRevenue = await _unitOfWork.PaymentRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(p => p.Status == PaymentStatus.COMPLETED && p.CreatedDate.HasValue && p.IsDeleted == false)
                    .GroupBy(p => new { Year = p.CreatedDate.Value.Year, Month = p.CreatedDate.Value.Month })
                    .Select(g => new MonthlyRevenueDto
                    {
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        TotalRevenue = g.Sum(x => x.Amount)
                    })
                    .OrderBy(x => x.Year).ThenBy(x => x.Month)
                    .ToListAsync();

                // 2) Doanh thu theo ngày (giới hạn 5 ngày gần nhất)
                var dailyData = await _unitOfWork.PaymentRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(p => p.Status == PaymentStatus.COMPLETED && p.CreatedDate.HasValue && p.IsDeleted == false)
                    .GroupBy(p => p.CreatedDate.Value.Date)
                    .Select(g => new { Date = g.Key, TotalRevenue = g.Sum(x => x.Amount) })
                    .OrderByDescending(x => x.Date)
                    .Take(5)
                    .OrderBy(x => x.Date)
                    .ToListAsync();

                var dailyRevenueDtos = new List<DailyRevenueDto>();
                for (int i = 0; i < dailyData.Count; i++)
                {
                    var current = dailyData[i];
                    double changePercent = 0;
                    if (i > 0 && dailyData[i - 1].TotalRevenue > 0)
                    {
                        var previous = dailyData[i - 1];
                        changePercent = ((current.TotalRevenue - previous.TotalRevenue) / previous.TotalRevenue) * 100;
                    }

                    dailyRevenueDtos.Add(new DailyRevenueDto
                    {
                        Date = current.Date,
                        TotalRevenue = current.TotalRevenue,
                        ChangePercent = changePercent
                    });
                }

                // 3) Tính số tổ chức (IsDeleted = false)
                var activeOrganizationsCount = await _unitOfWork.OrganizationRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(o => o.IsDeleted == false)
                    .CountAsync();

                // 4) Số lượng thiết bị (IsDeleted = false)
                var totalDevices = await _unitOfWork.DeviceRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(d => d.IsDeleted == false)
                    .CountAsync();

                var assignedDevicesCount = await _unitOfWork.DeviceAssignmentRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(da => da.IsDeleted == false)
                    .Select(da => da.Id)
                    .Distinct()
                    .CountAsync();

                // 5) Tổng số công ty (IsDeleted = false)
                var totalCompanies = await _unitOfWork.CompanyRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(c => c.IsDeleted == false)
                    .CountAsync();

                // 6) Tính % mua gói dịch vụ
                var subscriptionGroups = await _unitOfWork.OrderSubscriptionRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Include(os => os.Subscription)
                    .Where(os => os.IsDeleted == false
                                 && os.Subscription.IsDeleted == false
                                 && os.Subscription.PackageType != PackageType.ENTERPRISE)
                    .GroupBy(os => new { os.SubscriptionId, os.Subscription.SubscriptionName })
                    .Select(g => new
                    {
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
                        PurchasePercentage = totalPurchaseCount > 0
                            ? ((double)x.PurchaseCount / totalPurchaseCount) * 100
                            : 0
                    })
                    .ToList();

                // 7) Doanh thu theo tuần (IsDeleted = false)
                var currentYear = DateTime.Now.Year;
                var currentMonth = DateTime.Now.Month;
                var startOfMonth = new DateTime(currentYear, currentMonth, 1);
                var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                var paymentsInCurrentMonth = await _unitOfWork.PaymentRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(p => p.Status == PaymentStatus.COMPLETED && p.CreatedDate.HasValue && p.IsDeleted == false)
                    .Where(p => p.CreatedDate.Value.Date >= startOfMonth && p.CreatedDate.Value.Date <= endOfMonth)
                    .Select(p => new { p.Amount, p.CreatedDate })
                    .ToListAsync();

                var weeklyGroups = new Dictionary<int, double>
                {
                    { 1, 0 },
                    { 2, 0 },
                    { 3, 0 },
                    { 4, 0 }
                };

                foreach (var p in paymentsInCurrentMonth)
                {
                    int day = p.CreatedDate.Value.Day;
                    if (day >= 1 && day <= 7)
                    {
                        weeklyGroups[1] += p.Amount;
                    }
                    else if (day >= 8 && day <= 14)
                    {
                        weeklyGroups[2] += p.Amount;
                    }
                    else if (day >= 15 && day <= 21)
                    {
                        weeklyGroups[3] += p.Amount;
                    }
                    else
                    {
                        weeklyGroups[4] += p.Amount;
                    }
                }

                var weeklyRevenueDtos = weeklyGroups
                    .Select(kvp => new WeeklyRevenueDto
                    {
                        WeekNumber = kvp.Key, // 1..4
                        TotalRevenue = kvp.Value
                    })
                    .OrderBy(x => x.WeekNumber)
                    .ToList();

                // 8) Order gần nhất (IsDeleted = false, OrderStatus = COMPLETED)
                var recentOrders = await _unitOfWork.OrderRepository
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(o => o.CreatedDate.HasValue && o.IsDeleted == false && o.OrderStatus == OrderStatus.COMPLETED)
                    .OrderByDescending(o => o.CreatedDate)
                    .Take(5)
                    .Select(o => new OrderDto
                    {
                        OrderId = o.Code ?? o.Id.ToString(),
                        CreatedDate = o.CreatedDate.Value,
                        TotalPrice = o.TotalPrice,
                        OrderStatus = o.OrderStatus.ToString(),
                        CompanyName = o.Company.CompanyName
                    })
                    .ToListAsync();

                // After fetching the data, build the DTO
                var result = new DashboardOverviewDto
                {
                    MonthlyRevenue = monthlyRevenue,
                    DailyRevenue = dailyRevenueDtos,
                    ActiveOrganizations = activeOrganizationsCount,
                    TotalDevices = totalDevices,
                    AssignedDevices = assignedDevicesCount,
                    TotalCompanies = totalCompanies,
                    SubscriptionPurchasePercentages = subscriptionPurchasePercentages,
                    WeeklyRevenue = weeklyRevenueDtos,
                    RecentOrders = recentOrders
                };

                // Save the result to Redis cache with an expiration time (e.g., 1 minutes)
                var serializedResult =
                    JsonSerializer.Serialize(BaseResponse<DashboardOverviewDto>.SuccessResult(result));
                await redisDb.StringSetAsync("DashboardOverview", serializedResult, TimeSpan.FromMinutes(1));

                return BaseResponse<DashboardOverviewDto>.SuccessResult(result);
            }
            catch (Exception ex)
            {
                return BaseResponse<DashboardOverviewDto>.ErrorResult("Internal server error",
                    new List<string> { ex.ToString() });
            }
        }
    }
}