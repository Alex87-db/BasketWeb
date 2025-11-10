namespace Backend.Models;

public class Foul
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public string Team { get; set; } = default!; // 'home' | 'away'
    public int? PlayerId { get; set; }           // opcional
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
