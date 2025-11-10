namespace Backend.Models;

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string? City { get; set; }
}
