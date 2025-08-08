using System;

namespace ChatRealtimeApp.Models
{
    public class Message
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Content { get; set; }
        public string? RoomName { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
