using ETL.Contracts.Enums;
using ETL.Contracts.Events;
using ETL.Worker.Infrastructure;
using ETL.Worker.Options;
using Microsoft.Extensions.Options;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;

namespace ETL.Worker.Pipeline.Phases;

public class PersonRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class DataExtractorService(
    IEtlProgressPublisher publisher, 
    TimeProvider timeProvider, 
    IOptions<WorkerOptions> options,
    ILogger<DataExtractorService> logger) : IDataExtractor
{
    public async Task<string> ExtractAsync(Guid jobId, string sourceFilePath, int recordCount, CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting extraction for JobId {JobId}, total {Records} from {File}", jobId, recordCount, sourceFilePath);
        var start = timeProvider.GetTimestamp();

        var extractedFilePath = Path.Combine(Path.GetDirectoryName(sourceFilePath)!, $"extracted_{jobId}.csv");
        
        int delay = options.Value.DelayPerRecordMs;
        int milestone = Math.Max(1, recordCount / 10); // Atualiza a cada 10%

        using var reader = new StreamReader(sourceFilePath);
        using var csvReader = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true });
        
        using var writer = new StreamWriter(extractedFilePath);
        using var csvWriter = new CsvWriter(writer, CultureInfo.InvariantCulture);
        
        csvWriter.WriteHeader<PersonRecord>();
        await csvWriter.NextRecordAsync();

        int i = 0;
        await foreach (var record in csvReader.GetRecordsAsync<PersonRecord>(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            // Simula I/O ou tempo de rede para nao acabar em 1 ms
            if (delay > 0) await Task.Delay(delay, cancellationToken);
            
            // "Extrai" (Apenas copiando por enquanto, poderia filtrar)
            if (record.Age >= 18) // Exemplo: Extrair apenas maiores de idade
            {
                csvWriter.WriteRecord(record);
                await csvWriter.NextRecordAsync();
            }

            i++;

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

        return extractedFilePath;
    }
}
