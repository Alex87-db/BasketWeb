using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers
{
    // ========== DTOs usados por el frontend ==========

    public class CreateTeamDto
    {
        public string Name { get; set; } = string.Empty;
        public string? City { get; set; }
    }

    public class GameCreateDto
    {
        public int HomeTeamId { get; set; }
        public int AwayTeamId { get; set; }
        public int QuarterSeconds { get; set; } = 600; // 10:00 por cuarto
    }

    public class ScoreDto
    {
        public string Team { get; set; } = string.Empty; // "home" | "away"
        public int Points { get; set; }                  // 1 | 2 | 3
    }

    public class FoulDto
    {
        public string Team { get; set; } = string.Empty; // "home" | "away"
        public int? PlayerId { get; set; }
    }

    public class StateDto
    {
        public int? Quarter { get; set; }
        public int? QuarterSeconds { get; set; }
        public bool? IsRunning { get; set; }
    }

    // Para que el front pinte faltas resumidas
    public class FoulItemDto
    {
        public int Id { get; set; }
        public int GameId { get; set; }
        public string Team { get; set; } = string.Empty; // "home" | "away"
        public int? PlayerId { get; set; }
    }

    // Respuesta compacta de juego para el marcador
    public class GameResponse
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
        public List<FoulItemDto> Fouls { get; set; } = new();
    }

    [ApiController]
    [Route("api/[controller]")]
    public class ScoreboardController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ScoreboardController(AppDbContext db)
        {
            _db = db;
        }

        // ==================== TEAMS ====================

        [HttpGet("teams")]
        public async Task<ActionResult<IEnumerable<Team>>> GetTeams()
        {
            var teams = await _db.Teams
                .OrderBy(t => t.Name)
                .ToListAsync();

            return Ok(teams);
        }

        [HttpPost("teams")]
        public async Task<ActionResult<Team>> CreateTeam([FromBody] CreateTeamDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("El nombre del equipo es obligatorio.");

            var exists = await _db.Teams.AnyAsync(t => t.Name == dto.Name.Trim());
            if (exists)
                return Conflict("Ya existe un equipo con ese nombre.");

            var team = new Team
            {
                Name = dto.Name.Trim(),
                City = dto.City?.Trim()
            };

            _db.Teams.Add(team);
            await _db.SaveChangesAsync();

            return Ok(team);
        }

        // ==================== GAMES (lista / detalle / crear) ====================

        [HttpGet("games")]
        public async Task<ActionResult<IEnumerable<GameResponse>>> ListGames()
        {
            var games = await _db.Games
                .OrderByDescending(g => g.Id)
                .ToListAsync();

            if (!games.Any())
                return Ok(new List<GameResponse>());

            var gameIds = games.Select(g => g.Id).ToList();

            var events = await _db.GameEvents
                .Where(e => gameIds.Contains(e.GameId))
                .OrderBy(e => e.CreatedAt)
                .ToListAsync();

            var response = games
                .Select(g => MapGameToResponse(g, events.Where(e => e.GameId == g.Id)))
                .ToList();

            return Ok(response);
        }

        [HttpGet("games/{id:int}")]
        public async Task<ActionResult<GameResponse>> GetGame(int id)
        {
            var game = await _db.Games.FindAsync(id);
            if (game == null)
                return NotFound();

            var evts = await _db.GameEvents
                .Where(e => e.GameId == id)
                .OrderBy(e => e.CreatedAt)
                .ToListAsync();

            return Ok(MapGameToResponse(game, evts));
        }

        [HttpPost("games")]
        public async Task<ActionResult<GameResponse>> CreateGame([FromBody] GameCreateDto dto)
        {
            if (dto.HomeTeamId == dto.AwayTeamId)
                return BadRequest("Los equipos deben ser distintos.");

            var home = await _db.Teams.FindAsync(dto.HomeTeamId);
            var away = await _db.Teams.FindAsync(dto.AwayTeamId);
            if (home == null || away == null)
                return BadRequest("Equipo(s) inválido(s).");

            var game = new Game
            {
                HomeTeamId = dto.HomeTeamId,
                AwayTeamId = dto.AwayTeamId,
                Quarter = 1,
                QuarterSeconds = dto.QuarterSeconds > 0 ? dto.QuarterSeconds : 600,
                IsRunning = false,
                HomeScore = 0,
                AwayScore = 0,
                Finished = false
            };

            _db.Games.Add(game);
            await _db.SaveChangesAsync();

            // Sin eventos todavía
            return CreatedAtAction(
                nameof(GetGame),
                new { id = game.Id },
                MapGameToResponse(game, Enumerable.Empty<GameEvent>())
            );
        }

        // ==================== SCORE ====================

        [HttpPost("games/{id:int}/score")]
        public async Task<ActionResult<GameResponse>> Score(int id, [FromBody] ScoreDto dto)
        {
            var game = await _db.Games.FindAsync(id);
            if (game == null)
                return NotFound();
            if (game.Finished)
                return BadRequest("El juego está finalizado.");

            if (dto.Team != "home" && dto.Team != "away")
                return BadRequest("Equipo inválido.");
            if (dto.Points is not (1 or 2 or 3))
                return BadRequest("Puntos inválidos.");

            int deltaHome = 0;
            int deltaAway = 0;

            if (dto.Team == "home")
            {
                game.HomeScore += dto.Points;
                deltaHome = dto.Points;
            }
            else
            {
                game.AwayScore += dto.Points;
                deltaAway = dto.Points;
            }

            _db.GameEvents.Add(new GameEvent
            {
                GameId = id,
                CreatedAt = DateTime.UtcNow,
                Quarter = game.Quarter,
                EventType = GameEventType.Score,
                Team = dto.Team,
                DeltaHome = deltaHome,
                DeltaAway = deltaAway
            });

            await _db.SaveChangesAsync();

            var evts = await _db.GameEvents
                .Where(e => e.GameId == id)
                .OrderBy(e => e.CreatedAt)
                .ToListAsync();

            return Ok(MapGameToResponse(game, evts));
        }

        // ==================== FOUL ====================

        [HttpPost("games/{id:int}/foul")]
        public async Task<ActionResult<GameResponse>> Foul(int id, [FromBody] FoulDto dto)
        {
            var game = await _db.Games.FindAsync(id);
            if (game == null)
                return NotFound();
            if (game.Finished)
                return BadRequest("El juego está finalizado.");
            if (dto.Team != "home" && dto.Team != "away")
                return BadRequest("Equipo inválido.");

            _db.GameEvents.Add(new GameEvent
            {
                GameId = id,
                CreatedAt = DateTime.UtcNow,
                Quarter = game.Quarter,
                EventType = GameEventType.Foul,
                Team = dto.Team,
                PlayerId = dto.PlayerId,
                DeltaHome = 0,
                DeltaAway = 0
            });

            await _db.SaveChangesAsync();

            var evts = await _db.GameEvents
                .Where(e => e.GameId == id)
                .OrderBy(e => e.CreatedAt)
                .ToListAsync();

            return Ok(MapGameToResponse(game, evts));
        }

        // ==================== UNDO ====================

        [HttpPost("games/{id:int}/undo")]
        public async Task<ActionResult<GameResponse>> Undo(int id)
        {
            var game = await _db.Games.FindAsync(id);
            if (game == null)
                return NotFound();

            var last = await _db.GameEvents
                .Where(e => e.GameId == id)
                .OrderByDescending(e => e.CreatedAt)
                .FirstOrDefaultAsync();

            if (last == null)
                return BadRequest("No hay eventos para deshacer.");

            if (last.EventType == GameEventType.Score)
            {
                game.HomeScore -= last.DeltaHome ?? 0;
                game.AwayScore -= last.DeltaAway ?? 0;

                if (game.HomeScore < 0) game.HomeScore = 0;
                if (game.AwayScore < 0) game.AwayScore = 0;
            }

            _db.GameEvents.Remove(last);
            await _db.SaveChangesAsync();

            var evts = await _db.GameEvents
                .Where(e => e.GameId == id)
                .OrderBy(e => e.CreatedAt)
                .ToListAsync();

            return Ok(MapGameToResponse(game, evts));
        }

        // ==================== STATE (cuarto, reloj, start/pause) ====================

        [HttpPost("games/{id:int}/state")]
        public async Task<ActionResult<GameResponse>> UpdateState(int id, [FromBody] StateDto dto)
        {
            var game = await _db.Games.FindAsync(id);
            if (game == null)
                return NotFound();
            if (game.Finished)
                return BadRequest("El juego está finalizado.");

            // Cambiar cuarto
            if (dto.Quarter.HasValue && dto.Quarter.Value >= 1 && dto.Quarter.Value <= 4)
            {
                game.Quarter = dto.Quarter.Value;

                _db.GameEvents.Add(new GameEvent
                {
                    GameId = id,
                    CreatedAt = DateTime.UtcNow,
                    Quarter = game.Quarter,
                    EventType = GameEventType.QuarterChanged,
                    Team = null,
                    DeltaHome = 0,
                    DeltaAway = 0
                });
            }

            // Actualizar reloj
            if (dto.QuarterSeconds.HasValue && dto.QuarterSeconds.Value >= 0)
            {
                game.QuarterSeconds = dto.QuarterSeconds.Value;
            }

            // Start / Pause
            if (dto.IsRunning.HasValue)
            {
                game.IsRunning = dto.IsRunning.Value;

                _db.GameEvents.Add(new GameEvent
                {
                    GameId = id,
                    CreatedAt = DateTime.UtcNow,
                    Quarter = game.Quarter,
                    EventType = dto.IsRunning.Value
                        ? GameEventType.TimerStarted
                        : GameEventType.TimerPaused,
                    Team = null,
                    DeltaHome = 0,
                    DeltaAway = 0
                });
            }

            await _db.SaveChangesAsync();

            var evts = await _db.GameEvents
                .Where(e => e.GameId == id)
                .OrderBy(e => e.CreatedAt)
                .ToListAsync();

            return Ok(MapGameToResponse(game, evts));
        }

        // ==================== FINISH ====================

        [HttpPost("games/{id:int}/finish")]
        public async Task<ActionResult<object>> Finish(int id)
        {
            var game = await _db.Games.FindAsync(id);
            if (game == null)
                return NotFound();
            if (game.Finished)
                return BadRequest("El juego ya estaba finalizado.");

            game.Finished = true;

            _db.GameEvents.Add(new GameEvent
            {
                GameId = id,
                CreatedAt = DateTime.UtcNow,
                Quarter = game.Quarter,
                EventType = GameEventType.GameFinished,
                Team = null,
                DeltaHome = 0,
                DeltaAway = 0
            });

            await _db.SaveChangesAsync();

            var evts = await _db.GameEvents
                .Where(e => e.GameId == id)
                .OrderBy(e => e.CreatedAt)
                .ToListAsync();

            return Ok(new
            {
                ok = true,
                message = "Juego finalizado",
                game = MapGameToResponse(game, evts)
            });
        }

        // ==================== EVENTS (Acta detallada) ====================

        [HttpGet("games/{id:int}/events")]
        public async Task<ActionResult<IEnumerable<GameEvent>>> GetEvents(int id)
        {
            var exists = await _db.Games.AnyAsync(g => g.Id == id);
            if (!exists)
                return NotFound();

            var evts = await _db.GameEvents
                .Where(e => e.GameId == id)
                .OrderBy(e => e.CreatedAt)
                .ToListAsync();

            return Ok(evts);
        }

        // ==================== SEED ====================

        [HttpPost("seed")]
        public async Task<ActionResult> Seed()
        {
            if (!await _db.Teams.AnyAsync())
            {
                _db.Teams.AddRange(
                    new Team { Name = "Tigres", City = "Norte" },
                    new Team { Name = "Águilas", City = "Sur" },
                    new Team { Name = "Lobos", City = "Centro" },
                    new Team { Name = "UMG", City = "Campus" }
                );
            }

            if (!await _db.Users.AnyAsync())
            {
                // Usuario demo simple (si ya tienes auth real, ajusta o quita esto)
                _db.Users.Add(new User
                {
                    Username = "admin",
                    PasswordHash = "admin", // en real debería estar hasheado
                    Role = "Admin"
                });
            }

            await _db.SaveChangesAsync();

            return Ok(new { ok = true });
        }

        // ==================== Helper ====================

        private static GameResponse MapGameToResponse(Game g, IEnumerable<GameEvent> events)
        {
            var fouls = events
                .Where(e => e.EventType == GameEventType.Foul)
                .Select(e => new FoulItemDto
                {
                    Id = e.Id,
                    GameId = e.GameId,
                    Team = e.Team ?? "home",
                    PlayerId = e.PlayerId
                })
                .ToList();

            return new GameResponse
            {
                Id = g.Id,
                HomeTeamId = g.HomeTeamId,
                AwayTeamId = g.AwayTeamId,
                HomeScore = g.HomeScore,
                AwayScore = g.AwayScore,
                Quarter = g.Quarter,
                QuarterSeconds = g.QuarterSeconds,
                IsRunning = g.IsRunning,
                Finished = g.Finished,
                Fouls = fouls
            };
        }
    }
}
