using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PlayersController : ControllerBase
    {
        private readonly AppDbContext _db;

        public PlayersController(AppDbContext db)
        {
            _db = db;
        }

        // GET: api/players/team/5
        [HttpGet("team/{teamId:int}")]
        public async Task<IActionResult> ListByTeam(int teamId)
        {
            var exists = await _db.Teams.AnyAsync(t => t.Id == teamId);
            if (!exists)
                return NotFound($"No existe el equipo con Id {teamId}");

            var players = await _db.Players
                .Where(p => p.TeamId == teamId)
                .OrderBy(p => p.FullName)
                .ToListAsync();

            return Ok(players);
        }

        public class PlayerCreateRequest
        {
            public int TeamId { get; set; }
            public string FullName { get; set; } = null!;
            public int? Number { get; set; }
            public string? Position { get; set; }
            public int? Nationality { get; set; }
            public int? HeightCm { get; set; }
            public int? Age { get; set; }
            public string? NationalityText { get; set; }
        }

        // POST: api/players
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] PlayerCreateRequest request)
        {
            if (!await _db.Teams.AnyAsync(t => t.Id == request.TeamId))
                return BadRequest("El equipo especificado no existe.");

            if (string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest("El nombre del jugador es obligatorio.");

            var player = new Player
            {
                TeamId = request.TeamId,
                FullName = request.FullName.Trim(),
                Number = request.Number,
                Position = request.Position,
                HeightCm = request.HeightCm,
                Age = request.Age,
                Nationality = request.NationalityText
            };

            _db.Players.Add(player);
            await _db.SaveChangesAsync();

            return Ok(player);
        }

        // PUT: api/players/10
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] PlayerCreateRequest request)
        {
            var player = await _db.Players.FindAsync(id);
            if (player == null)
                return NotFound("Jugador no encontrado.");

            if (!await _db.Teams.AnyAsync(t => t.Id == request.TeamId))
                return BadRequest("El equipo especificado no existe.");

            if (string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest("El nombre del jugador es obligatorio.");

            player.TeamId = request.TeamId;
            player.FullName = request.FullName.Trim();
            player.Number = request.Number;
            player.Position = request.Position;
            player.HeightCm = request.HeightCm;
            player.Age = request.Age;
            player.Nationality = request.NationalityText;

            await _db.SaveChangesAsync();
            return Ok(player);
        }

        // DELETE: api/players/10
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var player = await _db.Players.FindAsync(id);
            if (player == null)
                return NotFound("Jugador no encontrado.");

            _db.Players.Remove(player);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
