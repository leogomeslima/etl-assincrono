using ETL.Api.Infrastructure.Messaging;
using ETL.Api.Infrastructure.Persistence;
using ETL.Api.Models;
using ETL.Contracts.Events;
using Microsoft.AspNetCore.Mvc;
using Bogus;
using System.IO;
using System.Text;

namespace ETL.Api.Endpoints;

public static class EtlJobEndpoints
{
    public static void MapEtlJobEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/etl/jobs");

        group.MapPost("/", async (
            [FromBody] EtlJobStartRequest request,
            IJobRepository repository,
            IEtlJobPublisher publisher,
            HttpContext context,
            TimeProvider timeProvider,
            CancellationToken cancellationToken) =>
        {
            var jobId = CreateGuidV7();
            var correlationId = context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

            // Persiste o job com status Queued (Na Fila)
            await repository.CreateJobAsync(jobId, correlationId, request, cancellationToken);

            // Gera o CSV fisico usando Bogus
            var dataDir = Path.Combine(Directory.GetParent(Directory.GetCurrentDirectory())!.Parent!.FullName, "data");
            Directory.CreateDirectory(dataDir);
            var sourceFilePath = Path.Combine(dataDir, $"source_{jobId}.csv");

            // Gerador falso de pessoas
            var faker = new Faker<PersonData>()
                .RuleFor(p => p.Id, f => f.IndexFaker + 1)
                .RuleFor(p => p.Name, f => f.Person.FullName)
                .RuleFor(p => p.Email, f => f.Person.Email)
                .RuleFor(p => p.Age, f => f.Random.Int(18, 80))
                .RuleFor(p => p.Status, f => f.PickRandom("Active", "Inactive", "Pending"));

            await using (var writer = new StreamWriter(sourceFilePath, false, Encoding.UTF8))
            {
                await writer.WriteLineAsync("Id,Name,Email,Age,Status");
                // Usamos loop para nao prender memoria gerando tudo de uma vez
                for(int i = 0; i < request.RecordCount; i++)
                {
                    var p = faker.Generate();
                    await writer.WriteLineAsync($"{p.Id},{p.Name},{p.Email},{p.Age},{p.Status}");
                }
            }

            var jobEvent = new EtlJobRequestedEvent(
                jobId,
                timeProvider.GetUtcNow(),
                request.TargetDatabase,
                request.RecordCount,
                request.BatchSize,
                correlationId,
                sourceFilePath
            );

            // Publish to RabbitMQ
            await publisher.PublishJobRequestedAsync(jobEvent, cancellationToken);

            return Results.Accepted($"/api/etl/jobs/{jobId}", new { JobId = jobId, StatusUrl = $"/api/etl/jobs/{jobId}" });
        })
        .WithName("StartEtlJob")
        .AddEndpointFilter<ValidationFilter<EtlJobStartRequest>>();

        group.MapGet("/{jobId:guid}", async (
            Guid jobId,
            IJobRepository repository,
            CancellationToken cancellationToken) =>
        {
            var job = await repository.GetJobAsync(jobId, cancellationToken);
            return job is not null ? Results.Ok(job) : Results.NotFound();
        })
        .WithName("GetEtlJobStatus");
    }

    // UUIDv7 is natively supported in .NET 9 via Guid.CreateVersion7()
    private static Guid CreateGuidV7() => Guid.CreateVersion7();
}

public class PersonData
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class ValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var argument = context.Arguments.FirstOrDefault(a => a is T);
        if (argument is null) return await next(context);

        var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(argument);
        var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(argument, validationContext, validationResults, true);

        if (!isValid)
        {
            var errors = validationResults.ToDictionary(
                v => v.MemberNames.FirstOrDefault() ?? string.Empty,
                v => new[] { v.ErrorMessage ?? "Invalid" }
            );
            return Results.ValidationProblem(errors);
        }

        return await next(context);
    }
}
