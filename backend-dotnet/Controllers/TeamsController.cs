using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Data;
using Backend.Models; // ajusta si tu namespace de modelos es distinto

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TeamsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public TeamsController(AppDbContext db)
        {
            _db = db;
        }

        // GET: /api/teams?search=xxx
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Team>>> GetTeams([FromQuery] string? search)
        {
            var query = _db.Teams.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(t =>
                    t.Name.ToLower().Contains(s) ||
                    (t.City != null && t.City.ToLower().Contains(s)));
            }

            var list = await query
                .OrderBy(t => t.Name)
                .ToListAsync();

            return Ok(list);
        }

        // GET: /api/teams/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Team>> GetTeam(int id)
        {
            var team = await _db.Teams.FindAsync(id);
            if (team == null) return NotFound();
            return Ok(team);
        }

        // POST: /api/teams
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Team>> CreateTeam([FromBody] Team dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("El nombre del equipo es obligatorio.");

            var team = new Team
            {
                Name = dto.Name.Trim(),
                City = string.IsNullOrWhiteSpace(dto.City) ? null : dto.City.Trim(),
                LogoUrl = string.IsNullOrWhiteSpace(dto.LogoUrl) ? null : dto.LogoUrl.Trim()
            };

            _db.Teams.Add(team);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTeam), new { id = team.Id }, team);
        }

        // PUT: /api/teams/{id}
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Team>> UpdateTeam(int id, [FromBody] Team dto)
        {
            var team = await _db.Teams.FindAsync(id);
            if (team == null) return NotFound();

            if (dto == null || string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("El nombre del equipo es obligatorio.");

            team.Name = dto.Name.Trim();
            team.City = string.IsNullOrWhiteSpace(dto.City) ? null : dto.City.Trim();
            team.LogoUrl = string.IsNullOrWhiteSpace(dto.LogoUrl) ? null : dto.LogoUrl.Trim();

            await _db.SaveChangesAsync();
            return Ok(team);
        }

        // DELETE: /api/teams/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteTeam(int id)
        {
            var team = await _db.Teams.FindAsync(id);
            if (team == null)
                return NotFound();

            // No permitir borrar si está en algún juego
            var hasGames = await _db.Games
                .AnyAsync(g => g.HomeTeamId == id || g.AwayTeamId == id);

            if (hasGames)
                return BadRequest("No se puede eliminar el equipo porque tiene juegos asociados.");

            // Eliminar jugadores asociados (por TeamId)
            var players = _db.Players.Where(p => p.TeamId == id);
            _db.Players.RemoveRange(players);

            _db.Teams.Remove(team);
            await _db.SaveChangesAsync();

            return NoContent();
        }
    }
}
