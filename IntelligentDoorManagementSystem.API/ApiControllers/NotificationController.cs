using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.NotificationResponse;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications(bool popup = false, int pageIndex = 1, int pageSize = 10, string searchTerm = null)
    {
        try
        {
            if (popup)
            {
                var response = await _notificationService.GetPopUpNotificationsAsync();
                if (!response.Success)
                {
                    return BadRequest(response);
                }
                return Ok(response);
            }
            else
            {
                var response = await _notificationService.GetAllNotificationsAsync(pageIndex, pageSize, searchTerm);
                if (!response.Success)
                {
                    return BadRequest(response);
                }
                return Ok(response);
            }
        }
        catch (Exception ex)
        {
            return BadRequest(BaseListResponse<NotificationResponse>.ErrorResult(
                $"Error retrieving notifications: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPost("dismiss-all")]
    public async Task<IActionResult> DismissNotification()
    {
        try
        {
            await _notificationService.MarkAllNotificationsAsDismissedAsync();
            return Ok(new { message = "All notifications have been dismissed." });
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<string>.ErrorResult(
                $"Error dismissing notifications: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }
    
    [HttpPost("{id}/read")]
    public async Task<IActionResult> IsReadNotification(Guid id)
    {
        try
        {
            await _notificationService.MarkNotificationAsReadAsync(id);
            return Ok(new { message = $"Notification {id} has been marked as read." });
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<string>.ErrorResult(
                $"Error marking notification {id} as read: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }
    
    [HttpPost("check-subscriptions")]
    public async Task<IActionResult> CheckSubscriptionExpirations()
    {
        await _notificationService.CheckSubscriptionExpirationsAsync();
        return Ok(new { message = "Subscription expiration check initiated successfully." });
    }
}