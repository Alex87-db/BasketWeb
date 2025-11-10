namespace Backend.Models
{
    public class Game
    {
        public int Id { get; set; }

        public int HomeTeamId { get; set; }
        public int AwayTeamId { get; set; }

        public int Quarter { get; set; } = 1;          // 1..4
        public int QuarterSeconds { get; set; } = 600; // 10:00 por defecto

        public bool IsRunning { get; set; } = false;

        public int HomeScore { get; set; } = 0;
        public int AwayScore { get; set; } = 0;

        public bool Finished { get; set; } = false;

        // Navegación: EF usa estas para relacionar con otras tablas
        public List<Foul> Fouls { get; set; } = new();
        public List<GameEvent> Events { get; set; } = new();
    }
}
