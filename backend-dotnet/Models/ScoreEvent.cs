namespace Backend.Models;

public class ScoreEvent
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public string Team { get; set; } = default!; // 'home' | 'away'
    public int Points { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
