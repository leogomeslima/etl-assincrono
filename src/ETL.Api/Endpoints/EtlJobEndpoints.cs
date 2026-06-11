using ETL.Api.Infrastructure.Messaging;
using ETL.Api.Infrastructure.Persistence;
using ETL.Api.Models;
using ETL.Contracts.Events;
using Microsoft.AspNetCore.Mvc;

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

            // Persist job with Queued status
            await repository.CreateJobAsync(jobId, correlationId, request, cancellationToken);

            var jobEvent = new EtlJobRequestedEvent(
                jobId,
                timeProvider.GetUtcNow(),
                request.TargetDatabase,
                request.RecordCount,
                request.BatchSize,
                correlationId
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
