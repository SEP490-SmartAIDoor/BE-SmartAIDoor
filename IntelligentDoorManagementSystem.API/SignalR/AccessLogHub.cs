using Microsoft.AspNetCore.SignalR;

namespace IntelligentDoorManagementSystem.API.SignalR;

public class AccessLogHub : Hub
{
    public async Task SendAccessLogNotification(object accessLogData)
    {
        await Clients.All.SendAsync("ReceiveAccessLog", accessLogData);
    }
}