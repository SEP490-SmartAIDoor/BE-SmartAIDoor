using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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

    [HttpGet("all")]
    public async Task<IActionResult> GetAllNotifications(int pageIndex = 1, int pageSize = 10, string searchTerm = null)
    {
        var response = await _notificationService.GetAllNotificationsAsync(pageIndex, pageSize, searchTerm);
        return Ok(response);
    }

    [HttpGet("popup")]
    public async Task<IActionResult> GetPopUpNotifications()
    {
        var response = await _notificationService.GetPopUpNotificationsAsync();
        return Ok(response);
    }

    [HttpPost("dismiss")]
    public async Task<IActionResult> DismissNotification()
    {
        await _notificationService.MarkAllNotificationsAsDismissedAsync();
        return Ok(new { message = "Notification has been dismissed." });
    }
    
    [HttpPost("check-subscriptions")]
    public async Task<IActionResult> CheckSubscriptionExpirations()
    {
        await _notificationService.CheckSubscriptionExpirationsAsync();
        return Ok(new { message = "Subscription expiration check initiated successfully." });
    }
    
    [HttpPost("is-read/{id}")]
    public async Task<IActionResult> IsReadNotification(Guid id)
    {
        await _notificationService.MarkNotificationAsReadAsync(id);
        return Ok(new { message = "Notification has been as read." });
    }
    
}