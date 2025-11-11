using System.Text;
using Backend.Data;
using Backend.Models;
using Backend.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ========== CONNECTION STRING ==========
var conn = builder.Configuration.GetConnectionString("DefaultConnection")
           ?? "Server=localhost,1433;Database=BasketDB_U;User Id=sa;Password=Web2025!;Encrypt=False;TrustServerCertificate=True;";

// ========== DB CONTEXT ==========
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(conn, sql =>
    {
        sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
    });
});

// ========== IDENTITY / PASSWORD HASHER ==========
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// ========== JWT SERVICE ==========
builder.Services.AddScoped<JwtService>();

// ========== AUTHENTICATION / JWT ==========
var jwtSection = builder.Configuration.GetSection("JWT");
var jwtKey = jwtSection["Key"] ?? "UMG_Basket_Fallback_Key_Change_Me";

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false; // en producción, true si usas HTTPS real
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSection["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

// ========== AUTHORIZATION POLICIES ==========
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy =>
    {
        policy.RequireRole("Admin");
    });

    options.AddPolicy("Operator", policy =>
    {
        policy.RequireRole("Admin", "Operator");
    });
});

// ========== MVC / SWAGGER ==========
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ========== CORS ==========
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// ========== DB INIT + ADMIN SEED ==========
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

    db.Database.EnsureCreated();

    if (!db.Users.Any())
    {
        var admin = new User
        {
            Username = "admin",
            Role = "Admin",
            IsActive = true
        };

        admin.PasswordHash = hasher.HashPassword(admin, "Admin2025!");
        db.Users.Add(admin);
        db.SaveChanges();
    }
}

// ========== PIPELINE ==========
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
Backend.DbSeeder.Seed(app);

app.Run();
