using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DataController : ControllerBase
    {
        private readonly IHubContext<ChatHub> _hubContext;

        public DataController(IHubContext<ChatHub> hubContext)
        {
            _hubContext = hubContext;
        }

        [HttpGet]
        public async Task<IActionResult> GetData()
        {
            var data = new
            {
                timestamp = DateTime.UtcNow,
                value = new Random().Next(1, 100)
            };

            // Send notification through SignalR
            await _hubContext.Clients.All.SendAsync("ReceiveMessage",
                $"New data available: {data.value} at {data.timestamp}");

            return Ok(data);
        }
    }
}
