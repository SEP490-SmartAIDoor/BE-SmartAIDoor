using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

namespace BusinessLogicLayer.ServiceContracts;

public interface IDashboardService
{
    Task<BaseResponse<DashboardOverviewDto>> GetDashboardOverviewAsync();
}