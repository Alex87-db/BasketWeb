using Backend.Data;
using Backend.Models;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly JwtService _jwt;

    // En memoria para refresh demo (en prod usa tabla/redis)
    private static readonly Dictionary<string, string> RefreshStore = new(); // refreshToken -> username

    public AuthController(AppDbContext db, JwtService jwt)
    {
        _db = db; _jwt = jwt;
    }

    [HttpPost("register")]
    [Authorize(Roles = "operator")] // solo un operador existente puede crear usuarios nuevos
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        if (await _db.Users.AnyAsync(u => u.Username == dto.Username))
            return BadRequest(new { error = "Usuario ya existe" });

        var hash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
        var user = new User { Username = dto.Username, PasswordHash = hash, Role = dto.Role };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Ok(new { ok = true, user = new { user.Id, user.Username, user.Role } });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return Unauthorized(new { error = "Credenciales inválidas" });

        var access = _jwt.GenerateAccessToken(user);
        var refresh = Guid.NewGuid().ToString("N");
        RefreshStore[refresh] = user.Username;

        return Ok(new TokenResponse { AccessToken = access, RefreshToken = refresh, Username = user.Username, Role = user.Role });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] dynamic body)
    {
        string refresh = (string)body.refreshToken;
        if (!RefreshStore.TryGetValue(refresh, out var username))
            return Unauthorized(new { error = "Refresh inválido" });

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
        if (user is null) return Unauthorized(new { error = "Usuario no encontrado" });

        var access = _jwt.GenerateAccessToken(user);
        var newRefresh = Guid.NewGuid().ToString("N");
        RefreshStore.Remove(refresh);
        RefreshStore[newRefresh] = user.Username;

        return Ok(new TokenResponse { AccessToken = access, RefreshToken = newRefresh, Username = user.Username, Role = user.Role });
    }

    [HttpPost("logout")]
    public IActionResult Logout([FromBody] dynamic body)
    {
        string refresh = (string)body.refreshToken;
        if (RefreshStore.ContainsKey(refresh)) RefreshStore.Remove(refresh);
        return Ok(new { ok = true });
    }
}
