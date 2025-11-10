using Backend.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Connection string
var conn = builder.Configuration.GetConnectionString("DefaultConnection")
           ?? "Server=localhost,1433;Database=BasketDB_U;User Id=sa;Password=Web2025!;Encrypt=False;TrustServerCertificate=True;";

// DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(conn, sql =>
    {
        sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ===== CORS =====
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200") // frontend Angular
            .AllowAnyHeader()
            .AllowAnyMethod();
            // Si más adelante usas cookies/JWT en header Authorization, esto sigue bien.
    });
});

var app = builder.Build();

// Swagger solo en dev si quieres
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// IMPORTANTE: CORS antes de MapControllers
app.UseCors("AllowFrontend");

app.UseAuthorization();

app.MapControllers();

app.Run();
