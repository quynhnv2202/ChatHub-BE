using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ChatRealtimeApp.Data;
using ChatRealtimeApp.Models;
using ChatRealtimeApp.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ChatRealtimeApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IHubContext<ChatHub> _hubContext;

        public ChatController(AppDbContext context, IHubContext<ChatHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        [HttpPost("send")]
        [Authorize]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest request)
        {
            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
                return Unauthorized();

            var message = new Message
            {
                UserName = userName,
                Content = request.Content,
                RoomName = request.RoomName
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            // Gửi tin nhắn realtime qua SignalR
            if (!string.IsNullOrEmpty(request.RoomName))
            {
                await _hubContext.Clients.Group(request.RoomName).SendAsync("ReceiveMessage", userName, request.Content);
            }
            else
            {
                await _hubContext.Clients.All.SendAsync("ReceiveMessage", userName, request.Content);
            }

            return Ok(new { message = "Message sent successfully" });
        }

        [HttpGet("messages")]
        [Authorize]
        public async Task<IActionResult> GetMessages([FromQuery] string? roomName = null, [FromQuery] int limit = 50)
        {
            var query = _context.Messages.AsQueryable();

            if (!string.IsNullOrEmpty(roomName))
            {
                query = query.Where(m => m.RoomName == roomName);
            }
            else
            {
                query = query.Where(m => m.RoomName == null);
            }

            var messages = await query
                .OrderByDescending(m => m.CreatedAt)
                .Take(limit)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new
                {
                    m.Id,
                    m.UserName,
                    m.Content,
                    m.RoomName,
                    m.CreatedAt
                })
                .ToListAsync();

            return Ok(messages);
        }

        [HttpPost("join-room")]
        [Authorize]
        public async Task<IActionResult> JoinRoom([FromBody] JoinRoomRequest request)
        {
            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
                return Unauthorized();

            await _hubContext.Clients.Group(request.RoomName).SendAsync("UserJoined", $"{userName} joined {request.RoomName}");
            return Ok(new { message = "Joined room successfully" });
        }

        [HttpPost("leave-room")]
        [Authorize]
        public async Task<IActionResult> LeaveRoom([FromBody] LeaveRoomRequest request)
        {
            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
                return Unauthorized();

            await _hubContext.Clients.Group(request.RoomName).SendAsync("UserLeft", $"{userName} left {request.RoomName}");
            return Ok(new { message = "Left room successfully" });
        }
    }

    public class SendMessageRequest
    {
        public string Content { get; set; }
        public string? RoomName { get; set; }
    }

    public class JoinRoomRequest
    {
        public string RoomName { get; set; }
    }

    public class LeaveRoomRequest
    {
        public string RoomName { get; set; }
    }
}
