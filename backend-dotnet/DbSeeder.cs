using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend
{
    public static class DbSeeder
    {
        public static void Seed(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            // Asegura migraciones (funciona igual con SQL en Docker o Azure)
            db.Database.Migrate();

            // ===== Admin =====
            var admin = db.Users.FirstOrDefault(u => u.Username == "admin");
            if (admin == null)
            {
                admin = new User
                {
                    Username = "admin",
                    Role = "Admin",
                    IsActive = true
                };
                admin.PasswordHash = hasher.HashPassword(admin, "Admin2025!");
                db.Users.Add(admin);
            }

            // ===== Operador =====
            var operador = db.Users.FirstOrDefault(u => u.Username == "operador");
            if (operador == null)
            {
                operador = new User
                {
                    Username = "operador",
                    Role = "Operator",
                    IsActive = true
                };
                operador.PasswordHash = hasher.HashPassword(operador, "Operador2025!");
                db.Users.Add(operador);
            }

            // ===== Equipos demo =====
            if (!db.Teams.Any())
            {
                db.Teams.AddRange(
                    new Team { Name = "Tigres", City = "Norte" },
                    new Team { Name = "Águilas", City = "Sur" },
                    new Team { Name = "Lobos", City = "Centro" },
                    new Team { Name = "UMG", City = "Campus" }
                );
            }

            db.SaveChanges();
        }
    }
}
