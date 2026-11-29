using PersonajesApi.Services;
using PersonajesApi.Models;
using Microsoft.AspNetCore.Identity;
using PersonajesApi.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using PersonajesApi.Middleware;
using Serilog;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

// Configuracion de la API.
var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();

builder.Host.UseSerilog((contexto, configuracion) => configuracion.ReadFrom.Configuration(contexto.Configuration).Enrich.FromLogContext());

// Conexion a MySQL.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");

var versionMySql = Version.Parse(
    builder.Configuration["MySql:Version"] ?? "8.4.0"
);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(versionMySql),
        mySqlOptions => mySqlOptions.EnableRetryOnFailure()
    )
);
// Servicios del proyecto.
builder.Services.AddSingleton<CatalogoService>();
builder.Services.AddSingleton<CifradoService>();

// Controladores y Swagger.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Clave JWT.
var claveJwt = Convert.FromBase64String(
    builder.Configuration["Jwt:Clave"]!
);

// Autenticacion JWT.
builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme
).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;

    options.TokenValidationParameters =
        new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey =
                new SymmetricSecurityKey(claveJwt),

            ValidateIssuer = true,
            ValidIssuer = "CatalogoGalactico",

            ValidateAudience = true,
            ValidAudience = "CatalogoClientes",

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            NameClaimType = "sub",
            RoleClaimType = "role"
        };
});

builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

// Configuracion de CORS.
var origenPermitido = builder.Configuration["Cors:Origen"]
    ?? "http://localhost:3000";

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(origenPermitido)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Rate Limiting.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    // Limite global: 60 peticiones por minuto por IP.
    options.GlobalLimiter =
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString()
                    ?? "desconocida",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 60,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }
            )
        );

    // Limite de login: 5 peticiones por minuto por IP.
    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString()
                ?? "desconocida",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }
        )
    );
});

// Construimos la aplicacion.
var app = builder.Build();

// Inicializacion de la base de datos.
if (app.Configuration.GetValue("Database:Inicializar", true))
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await db.Database.MigrateAsync();

    if (!await db.Usuarios.AnyAsync())
    {
        var correo = app.Configuration["Admin:Email"];
        var password = app.Configuration["Admin:Password"];

        if (!string.IsNullOrWhiteSpace(correo)
            && !string.IsNullOrWhiteSpace(password)
            && password.Length >= 8)
        {
            var admin = new Usuario
            {
                Nombre = "Administrador Galactico",
                Correo = correo.Trim().ToLowerInvariant(),
                Rol = "Administrador"
            };

            var hasher = new PasswordHasher<Usuario>();

            admin.PasswordHash =
                hasher.HashPassword(admin, password);

            db.Usuarios.Add(admin);

            await db.SaveChangesAsync();

            app.Logger.LogInformation(
                "Administrador inicial creado correctamente"
            );
        }
        else
        {
            app.Logger.LogWarning(
                "Faltan credenciales del administrador inicial"
            );
        }
    }
}

app.UseMiddleware<ContextoPeticionMiddleware>();
app.UseExceptionHandler();

// Swagger.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseCors("Frontend");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous().DisableRateLimiting();

app.Run();
