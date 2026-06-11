using ETL.Contracts.Enums;
using ETL.Contracts.Events;
using ETL.Worker.Infrastructure;
using ETL.Worker.Options;
using Microsoft.Extensions.Options;

namespace ETL.Worker.Pipeline.Phases;

public class DataTransformerService(
    IEtlProgressPublisher publisher, 
    TimeProvider timeProvider, 
    IOptions<WorkerOptions> options,
    ILogger<DataTransformerService> logger) : IDataTransformer
{
    public async Task TransformAsync(Guid jobId, int recordCount, int batchSize, CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting transformation for JobId {JobId}", jobId);
        
        int totalBatches = (int)Math.Ceiling((double)recordCount / batchSize);
        int delay = options.Value.DelayPerRecordMs;
        var start = timeProvider.GetTimestamp();

        var batchTimes = new Queue<long>();

        for (int b = 1; b <= totalBatches; b++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var batchStart = timeProvider.GetTimestamp();

            int recordsInBatch = (b == totalBatches && recordCount % batchSize != 0) 
                ? recordCount % batchSize 
                : batchSize;

            await Task.Delay(delay * recordsInBatch, cancellationToken); // Simulando CPU

            var batchElapsed = timeProvider.GetElapsedTime(batchStart).Ticks;
            batchTimes.Enqueue(batchElapsed);
            if (batchTimes.Count > 3) batchTimes.Dequeue();

            long avgBatchTicks = (long)batchTimes.Average();
            int remainingBatches = totalBatches - b;
            long estimatedRemainingMs = TimeSpan.FromTicks(avgBatchTicks * remainingBatches).Milliseconds;

            int processed = b == totalBatches ? recordCount : b * batchSize;
            var elapsed = timeProvider.GetElapsedTime(start).TotalMilliseconds;
            var progress = (decimal)processed / recordCount * 100;

            // Simular erro para DLQ
            if (Random.Shared.NextDouble() < options.Value.FailureSimulationRate)
            {
                throw new InvalidOperationException("Simulated transformation failure.");
            }

            await publisher.PublishProgressAsync(new EtlProgressEvent(
                jobId, EtlJobStatus.Transforming, progress, processed, recordCount,
                b, totalBatches, (long)elapsed, estimatedRemainingMs, null
            ), cancellationToken);
        }
    }
}
