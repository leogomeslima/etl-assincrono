using ETL.Worker.Consumers;
using ETL.Worker.Infrastructure;
using ETL.Worker.Options;
using ETL.Worker.Pipeline;
using ETL.Worker.Pipeline.Phases;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using StackExchange.Redis;

var builder = Host.CreateApplicationBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("ServiceName", "ETL.Worker")
    .WriteTo.Console(new Serilog.Formatting.Json.JsonFormatter())
    .WriteTo.File("logs/etl-worker-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Logging.ClearProviders();
builder.Logging.AddSerilog();

// Configure Options
builder.Services.AddOptions<WorkerOptions>()
    .Bind(builder.Configuration.GetSection("Worker"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<RabbitMqOptions>()
    .Bind(builder.Configuration.GetSection("RabbitMq"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<RedisOptions>()
    .Bind(builder.Configuration.GetSection("Redis"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<PostgresOptions>()
    .Bind(builder.Configuration.GetSection("Postgres"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Configure OpenTelemetry
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("ETL.Worker"))
    .WithTracing(tracing => tracing
        .AddSource("ETL.Worker")
        .AddConsoleExporter()
    );

// Register Services
builder.Services.AddSingleton(TimeProvider.System);

// Configure Redis Multiplexer Singleton
builder.Services.AddSingleton<IConnectionMultiplexer>(sp => 
{
    var config = builder.Configuration.GetSection("Redis:ConnectionString").Value!;
    return ConnectionMultiplexer.Connect(config);
});

// Register Pipeline and Phases
builder.Services.AddScoped<IDataExtractor, DataExtractorService>();
builder.Services.AddScoped<IDataTransformer, DataTransformerService>();
builder.Services.AddScoped<IDataLoader, DataLoaderService>();
builder.Services.AddScoped<IEtlPipeline, EtlPipelineOrchestrator>();
builder.Services.AddSingleton<IEtlProgressPublisher, RedisEtlProgressPublisher>();

// Register Hosted Services
builder.Services.AddHostedService<EtlJobConsumer>();
builder.Services.AddHostedService<DlqMonitorService>();

var host = builder.Build();
host.Run();
