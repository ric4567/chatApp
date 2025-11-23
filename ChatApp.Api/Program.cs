using ChatApp.Application.Interfaces;
using ChatApp.Application.Validators;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Interfaces;
using ChatApp.Infrastructure.Data;
using ChatApp.Infrastructure.HealthChecks;
using ChatApp.Infrastructure.Messaging;
using ChatApp.Infrastructure.Repositories;
using ChatApp.Infrastructure.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var isTesting = builder.Environment.EnvironmentName == "Testing";
if (!isTesting)
{
    var loggerConfig = new LoggerConfiguration()
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console();

    if (builder.Configuration["SkipFileLogging"] != "true")
    {
        loggerConfig.WriteTo.File("logs/chatapp-.log", rollingInterval: RollingInterval.Day);
    }

    Log.Logger = loggerConfig.CreateLogger();
    builder.Host.UseSerilog();
}

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "ChatApp API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Database=chatapp;Username=postgres;Password=postgres";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;

    options.User.RequireUniqueEmail = true;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<IRoomRepository, RoomRepository>();

var rabbitMqConnection = builder.Configuration.GetConnectionString("RabbitMQ")
    ?? "amqp://guest:guest@localhost:5672/";

if (!isTesting && builder.Configuration["SkipRabbitMQ"] != "true")
{
    builder.Services.AddSingleton<IMessageBus>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<RabbitMQMessageBus>>();
        return new RabbitMQMessageBus(rabbitMqConnection, logger);
    });
}

builder.Services.AddHttpClient<IStockService, StooqStockService>();
builder.Services.AddScoped<IStockService, StooqStockService>();

var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? "TestSecretKeyForDevelopmentOnlyChangeInProduction12345678901234567890";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ChatApp";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ChatApp";

builder.Services.AddSingleton<ITokenService>(sp =>
    new TokenService(jwtSecret, jwtIssuer, jwtAudience));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
        
        options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new { error = "Unauthorized" }));
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ChatApp.Application.Commands.RegisterCommand).Assembly));
builder.Services.AddValidatorsFromAssemblyContaining<RegisterDtoValidator>();

if (!isTesting && builder.Configuration["SkipHealthChecks"] != "true")
{
    builder.Services.AddHealthChecks()
        .AddNpgSql(connectionString)
        .AddCheck("rabbitmq", new RabbitMQHealthCheck(rabbitMqConnection));
}

if (!isTesting && builder.Configuration["SkipHostedServices"] != "true")
{
    builder.Services.AddHostedService<StockCommandBotService>();
}

var app = builder.Build();

if (!isTesting && app.Configuration["SkipDatabaseMigration"] != "true")
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var roomRepository = scope.ServiceProvider.GetRequiredService<IRoomRepository>();

        try
        {
            var migrations = db.Database.GetMigrations();
            if (migrations.Any())
            {
                var pendingMigrations = await db.Database.GetPendingMigrationsAsync();
                if (pendingMigrations.Any())
                {
                    logger.LogInformation("Applying {Count} pending migrations", pendingMigrations.Count());
                    await db.Database.MigrateAsync();
                }
            }
            else
            {
                logger.LogInformation("No migrations found. Creating database schema...");
                await db.Database.EnsureCreatedAsync();
            }

            var generalRoom = await roomRepository.GetByNameAsync("General");
            if (generalRoom == null)
            {
                var defaultRoom = new Room
                {
                    Id = Guid.NewGuid(),
                    Name = "General",
                    Description = "General discussion room",
                    CreatedAt = DateTime.UtcNow
                };
                await roomRepository.AddAsync(defaultRoom);
                logger.LogInformation("Created default 'General' room");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while setting up the database");
            throw;
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!isTesting)
{
    app.UseSerilogRequestLogging();
}

app.UseCors(policy =>
{
    policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "http://localhost:5173" })
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

if (!isTesting && builder.Configuration["SkipHealthChecks"] != "true")
{
    app.MapHealthChecks("/health");
}

if (isTesting)
{
    await app.StartAsync();
}
else
{
    try
    {
        Log.Information("Starting ChatApp API");
        app.Run();
    }
    catch (Exception ex)
    {
        Log.Fatal(ex, "Application terminated unexpectedly");
        throw;
    }
    finally
    {
        Log.CloseAndFlush();
    }
}

public partial class Program
{ }