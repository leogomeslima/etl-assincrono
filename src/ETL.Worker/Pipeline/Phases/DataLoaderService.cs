using ETL.Contracts.Enums;
using ETL.Contracts.Events;
using ETL.Worker.Infrastructure;
using ETL.Worker.Options;
using Microsoft.Extensions.Options;

namespace ETL.Worker.Pipeline.Phases;

public class DataLoaderService(
    IEtlProgressPublisher publisher, 
    TimeProvider timeProvider, 
    IOptions<WorkerOptions> options,
    ILogger<DataLoaderService> logger) : IDataLoader
{
    public async Task LoadAsync(Guid jobId, int recordCount, string targetDatabase, CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting load for JobId {JobId} to {Database}", jobId, targetDatabase);
        var start = timeProvider.GetTimestamp();

        int delay = options.Value.DelayPerRecordMs;
        int milestone = Math.Max(1, recordCount / 10);

        for (int i = 1; i <= recordCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(delay, cancellationToken);

            if (i % milestone == 0 || i == recordCount)
            {
                var elapsed = timeProvider.GetElapsedTime(start).TotalMilliseconds;
                var progress = (decimal)i / recordCount * 100;
                
                await publisher.PublishProgressAsync(new EtlProgressEvent(
                    jobId, EtlJobStatus.Loading, progress, i, recordCount,
                    CurrentBatch: 0, TotalBatches: 0, (long)elapsed, null, null
                ), cancellationToken);
            }
        }
    }
}
