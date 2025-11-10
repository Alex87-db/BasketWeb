namespace Backend.Models;

public class Player
{
    public int Id { get; set; }
    public string FullName { get; set; } = default!;
    public int Number { get; set; }
    public string? Position { get; set; }

    public int TeamId { get; set; }
    public Team Team { get; set; } = default!;
}
