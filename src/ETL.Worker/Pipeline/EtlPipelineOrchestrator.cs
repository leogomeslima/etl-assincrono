using ETL.Contracts.Enums;
using ETL.Contracts.Events;
using ETL.Worker.Infrastructure;
using ETL.Worker.Pipeline.Phases;

namespace ETL.Worker.Pipeline;

public class EtlPipelineOrchestrator(
    IDataExtractor extractor,
    IDataTransformer transformer,
    IDataLoader loader,
    IEtlProgressPublisher publisher,
    TimeProvider timeProvider,
    ILogger<EtlPipelineOrchestrator> logger) : IEtlPipeline
{
    public async Task ExecutePipelineAsync(EtlJobRequestedEvent request, CancellationToken cancellationToken)
    {
        var start = timeProvider.GetTimestamp();
        
        try
        {
            await extractor.ExtractAsync(request.JobId, request.RecordCount, cancellationToken);
            await transformer.TransformAsync(request.JobId, request.RecordCount, request.BatchSize, cancellationToken);
            await loader.LoadAsync(request.JobId, request.RecordCount, request.TargetDatabase, cancellationToken);

            var elapsed = timeProvider.GetElapsedTime(start).TotalMilliseconds;
            
            await publisher.PublishProgressAsync(new EtlProgressEvent(
                request.JobId, EtlJobStatus.Completed, 100m, request.RecordCount, request.RecordCount,
                0, 0, (long)elapsed, 0, null
            ), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Pipeline execution was cancelled for JobId {JobId}", request.JobId);
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Pipeline execution failed for JobId {JobId}", request.JobId);
            var elapsed = timeProvider.GetElapsedTime(start).TotalMilliseconds;
            
            await publisher.PublishProgressAsync(new EtlProgressEvent(
                request.JobId, EtlJobStatus.Failed, 0, 0, request.RecordCount,
                0, 0, (long)elapsed, null, ex.Message
            ), cancellationToken);

            throw; // Re-throw to allow RabbitMQ retry / DLQ logic
        }
    }
}
