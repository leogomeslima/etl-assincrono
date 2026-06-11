using ETL.Notifications.Hubs;
using ETL.Notifications.Services;
using Serilog;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("ServiceName", "ETL.Notifications")
    .WriteTo.Console(new Serilog.Formatting.Json.JsonFormatter())
    .WriteTo.File("logs/etl-notifications-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Configure CORS
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowDashboard", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Required for SignalR
    });
});

// Configure SignalR
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

// Configure Redis Multiplexer Singleton
builder.Services.AddSingleton<IConnectionMultiplexer>(sp => 
{
    var config = builder.Configuration.GetSection("Redis:ConnectionString").Value!;
    return ConnectionMultiplexer.Connect(config);
});

// Register Hosted Service
builder.Services.AddHostedService<RedisSubscriberService>();

var app = builder.Build();

app.UseCors("AllowDashboard");

app.MapHub<EtlProgressHub>("/hubs/progress");

app.MapGet("/api/jobs/{jobId:guid}/progress", async (Guid jobId, IConnectionMultiplexer redis) => 
{
    var db = redis.GetDatabase();
    var hashKey = $"etl:job:{jobId}";
    
    if (!await db.KeyExistsAsync(hashKey)) return Results.NotFound();

    var entries = await db.HashGetAllAsync(hashKey);
    var dict = entries.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());

    return Results.Ok(dict);
});

app.MapGet("/health", () => Results.Ok("Healthy"));

app.Run();
