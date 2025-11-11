using System.Collections.Generic;

namespace Backend.Models
{
    public class Game
    {
        public int Id { get; set; }

        public int HomeTeamId { get; set; }
        public int AwayTeamId { get; set; }

        public int HomeScore { get; set; }
        public int AwayScore { get; set; }

        public int Quarter { get; set; }
        public int QuarterSeconds { get; set; }

        public bool IsRunning { get; set; }
        public bool Finished { get; set; }

        public Team? HomeTeam { get; set; }
        public Team? AwayTeam { get; set; }

        public ICollection<GameEvent> Events { get; set; } = new List<GameEvent>();
    }
}
