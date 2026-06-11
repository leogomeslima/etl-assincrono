using ETL.Contracts.Enums;
using ETL.Contracts.Events;
using ETL.Worker.Infrastructure;
using ETL.Worker.Options;
using Microsoft.Extensions.Options;

namespace ETL.Worker.Pipeline.Phases;

public class DataExtractorService(
    IEtlProgressPublisher publisher, 
    TimeProvider timeProvider, 
    IOptions<WorkerOptions> options,
    ILogger<DataExtractorService> logger) : IDataExtractor
{
    public async Task ExtractAsync(Guid jobId, int recordCount, CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting extraction for JobId {JobId}, total {Records}", jobId, recordCount);
        var start = timeProvider.GetTimestamp();

        int delay = options.Value.DelayPerRecordMs;
        int milestone = Math.Max(1, recordCount / 10); // 10%

        for (int i = 1; i <= recordCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(delay, cancellationToken); // Simulando I/O

            if (i % milestone == 0 || i == recordCount)
            {
                var elapsed = timeProvider.GetElapsedTime(start).TotalMilliseconds;
                var progress = (decimal)i / recordCount * 100;
                
                await publisher.PublishProgressAsync(new EtlProgressEvent(
                    jobId, EtlJobStatus.Extracting, progress, i, recordCount,
                    CurrentBatch: 0, TotalBatches: 0, (long)elapsed, null, null
                ), cancellationToken);
            }
        }
    }
}
