using ETL.Contracts.Enums;
using ETL.Contracts.Events;
using ETL.Worker.Infrastructure;
using ETL.Worker.Options;
using Microsoft.Extensions.Options;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;

namespace ETL.Worker.Pipeline.Phases;

public class DataTransformerService(
    IEtlProgressPublisher publisher, 
    TimeProvider timeProvider, 
    IOptions<WorkerOptions> options,
    ILogger<DataTransformerService> logger) : IDataTransformer
{
    public async Task<string> TransformAsync(Guid jobId, string extractedFilePath, int recordCount, int batchSize, CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting transformation for JobId {JobId} from {File}", jobId, extractedFilePath);
        var start = timeProvider.GetTimestamp();

        var transformedFilePath = Path.Combine(Path.GetDirectoryName(extractedFilePath)!, $"transformed_{jobId}.csv");

        int totalBatches = (int)Math.Ceiling((double)recordCount / batchSize);
        int delay = options.Value.DelayPerRecordMs;
        var batchTimes = new Queue<long>();

        using var reader = new StreamReader(extractedFilePath);
        using var csvReader = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true });
        
        using var writer = new StreamWriter(transformedFilePath);
        using var csvWriter = new CsvWriter(writer, CultureInfo.InvariantCulture);
        
        csvWriter.WriteHeader<PersonRecord>();
        await csvWriter.NextRecordAsync();

        var batch = new List<PersonRecord>(batchSize);
        int processed = 0;
        int currentBatchIdx = 0;

        await foreach (var record in csvReader.GetRecordsAsync<PersonRecord>(cancellationToken))
        {
            // Transformação
            record.Name = record.Name.ToUpper();
            record.Email = "*****" + record.Email.Substring(record.Email.IndexOf("@"));
            
            batch.Add(record);

            if (batch.Count == batchSize)
            {
                currentBatchIdx++;
                await ProcessBatchAsync(batch, csvWriter, jobId, currentBatchIdx, totalBatches, recordCount, start, delay, batchTimes, cancellationToken);
                processed += batch.Count;
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            currentBatchIdx++;
            await ProcessBatchAsync(batch, csvWriter, jobId, currentBatchIdx, totalBatches, recordCount, start, delay, batchTimes, cancellationToken);
        }

        return transformedFilePath;
    }

    private async Task ProcessBatchAsync(
        List<PersonRecord> batch, CsvWriter csvWriter, Guid jobId, int b, int totalBatches, int recordCount, 
        long start, int delay, Queue<long> batchTimes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var batchStart = timeProvider.GetTimestamp();

        // Simula CPU para o batch todo
        if (delay > 0) await Task.Delay(delay * batch.Count, cancellationToken);

        foreach (var r in batch)
        {
            csvWriter.WriteRecord(r);
            await csvWriter.NextRecordAsync();
        }

        var batchElapsed = timeProvider.GetElapsedTime(batchStart).Ticks;
        batchTimes.Enqueue(batchElapsed);
        if (batchTimes.Count > 3) batchTimes.Dequeue();

        long avgBatchTicks = (long)batchTimes.Average();
        int remainingBatches = totalBatches - b;
        long estimatedRemainingMs = TimeSpan.FromTicks(avgBatchTicks * remainingBatches).Milliseconds;

        int processed = b == totalBatches ? recordCount : b * batch.Capacity;
        var elapsed = timeProvider.GetElapsedTime(start).TotalMilliseconds;
        var progress = (decimal)processed / recordCount * 100;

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
