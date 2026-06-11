using ETL.Api.Endpoints;
using ETL.Api.Infrastructure.Messaging;
using ETL.Api.Infrastructure.Persistence;
using ETL.Api.Middleware;
using ETL.Api.Options;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("ServiceName", "ETL.Api")
    .WriteTo.Console(new Serilog.Formatting.Json.JsonFormatter())
    .WriteTo.File("logs/etl-api-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Configure Options
builder.Services.AddOptions<RabbitMqOptions>()
    .Bind(builder.Configuration.GetSection("RabbitMq"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<PostgresOptions>()
    .Bind(builder.Configuration.GetSection("Postgres"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Configure OpenTelemetry
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("ETL.Api"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddSource("ETL.Api")
        .AddConsoleExporter()
    );

// Register Services
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IEtlJobPublisher, RabbitMqEtlJobPublisher>();
builder.Services.AddScoped<IJobRepository, PostgresJobRepository>();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowDashboard", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Configure HealthChecks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetSection("Postgres:ConnectionString").Value ?? string.Empty);

var app = builder.Build();

app.UseCors("AllowDashboard");
app.UseMiddleware<CorrelationMiddleware>();

app.MapEtlJobEndpoints();

app.MapGet("/health", () => Results.Ok("Healthy"));

app.Run();
