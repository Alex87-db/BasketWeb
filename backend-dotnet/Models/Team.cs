using System.Collections.Generic;

namespace Backend.Models
{
    public class Team
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;
        public string? City { get; set; }
        public string? LogoUrl { get; set; }

        // Relación 1 - N con Player
        public ICollection<Player> Players { get; set; } = new List<Player>();
    }
}
