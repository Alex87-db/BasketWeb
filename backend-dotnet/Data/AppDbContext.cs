using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Team> Teams => Set<Team>();
        public DbSet<Game> Games => Set<Game>();
        public DbSet<Foul> Fouls => Set<Foul>();
        public DbSet<GameEvent> GameEvents => Set<GameEvent>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // USERS
            modelBuilder.Entity<User>(e =>
            {
                e.HasKey(x => x.Id);
                e.Property(x => x.Username).IsRequired().HasMaxLength(100);
                e.Property(x => x.PasswordHash).IsRequired().HasMaxLength(200);
                e.Property(x => x.Role).HasMaxLength(30);
            });

            // TEAMS
            modelBuilder.Entity<Team>(e =>
            {
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).IsRequired().HasMaxLength(120);
                e.Property(x => x.City).HasMaxLength(60);
            });

            // GAMES
            modelBuilder.Entity<Game>(e =>
            {
                e.HasKey(x => x.Id);

                e.Property(x => x.HomeTeamId).IsRequired();
                e.Property(x => x.AwayTeamId).IsRequired();

                e.Property(x => x.Quarter).IsRequired();
                e.Property(x => x.QuarterSeconds).IsRequired();

                e.Property(x => x.IsRunning).IsRequired();
                e.Property(x => x.HomeScore).IsRequired();
                e.Property(x => x.AwayScore).IsRequired();
                e.Property(x => x.Finished).IsRequired();

                // Relación con Fouls
                e.HasMany(x => x.Fouls)
                    .WithOne()
                    .HasForeignKey(f => f.GameId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Relación con GameEvents
                e.HasMany(x => x.Events)
                    .WithOne()
                    .HasForeignKey(ev => ev.GameId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // FOULS
            modelBuilder.Entity<Foul>(e =>
            {
                e.HasKey(x => x.Id);

                e.Property(x => x.GameId).IsRequired();
                e.Property(x => x.Team)
                    .IsRequired()
                    .HasMaxLength(10); // "home" | "away"

                e.Property(x => x.PlayerId)
                    .IsRequired(false);

                e.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            // GAME EVENTS
            modelBuilder.Entity<GameEvent>(e =>
            {
                e.HasKey(x => x.Id);

                e.Property(x => x.GameId).IsRequired();
                e.Property(x => x.Quarter).IsRequired();

                e.Property(x => x.EventType)
                    .HasConversion<string>()
                    .HasMaxLength(40)
                    .IsRequired();

                e.Property(x => x.Team)
                    .HasMaxLength(10)
                    .IsRequired(false);

                e.Property(x => x.PlayerId)
                    .IsRequired(false);

                e.Property(x => x.DeltaHome)
                    .IsRequired(false);

                e.Property(x => x.DeltaAway)
                    .IsRequired(false);

                e.Property(x => x.Notes)
                    .HasMaxLength(500)
                    .IsRequired(false);

                e.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
        }
    }
}
