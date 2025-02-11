using Microsoft.AspNetCore.SignalR;

namespace IntelligentDoorManagementSystem.API
{
    public class ChatHub : Hub
    {
        public async Task SendMessage(string sender, string message)
        {
            await Clients.All.SendAsync("ReceiveMessage", sender, message);
        }

        public override async Task OnConnectedAsync()
        {
            await Clients.All.SendAsync(
                "ReceiveMessage",
                "System",
                "A new user has joined the chat"
            );
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            await Clients.All.SendAsync("ReceiveMessage", "System", "A user has left the chat");
            await base.OnDisconnectedAsync(exception);
        }
    }
}
