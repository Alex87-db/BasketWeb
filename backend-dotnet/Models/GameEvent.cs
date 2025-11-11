using System;

namespace Backend.Models
{
    public class GameEvent
    {
        public int Id { get; set; }

        public int GameId { get; set; }
        public Game? Game { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int Quarter { get; set; }

        public GameEventType EventType { get; set; }

        // "home" | "away" | null
        public string? Team { get; set; }

        public int? PlayerId { get; set; }

        public int? DeltaHome { get; set; }
        public int? DeltaAway { get; set; }

        public string? Notes { get; set; }
    }
}
