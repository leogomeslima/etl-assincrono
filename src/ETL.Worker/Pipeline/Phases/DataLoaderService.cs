using ETL.Contracts.Enums;
using ETL.Contracts.Events;
using ETL.Worker.Infrastructure;
using ETL.Worker.Options;
using Microsoft.Extensions.Options;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using Npgsql;

namespace ETL.Worker.Pipeline.Phases;

public class DataLoaderService(
    IEtlProgressPublisher publisher, 
    TimeProvider timeProvider, 
    IOptions<WorkerOptions> options,
    IOptions<PostgresOptions> pgOptions,
    ILogger<DataLoaderService> logger) : IDataLoader
{
    public async Task LoadAsync(Guid jobId, string transformedFilePath, int recordCount, string targetDatabase, CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting load for JobId {JobId} to {Database} from {File}", jobId, targetDatabase, transformedFilePath);
        var start = timeProvider.GetTimestamp();

        // Criar a tabela se nao existir
        await using var conn = new NpgsqlConnection(pgOptions.Value.ConnectionString);
        await conn.OpenAsync(cancellationToken);

        await using (var cmd = new NpgsqlCommand(@"
            CREATE TABLE IF NOT EXISTS etl_users (
                record_id SERIAL PRIMARY KEY,
                user_id INT,
                name VARCHAR(255),
                email VARCHAR(255),
                age INT,
                status VARCHAR(50),
                job_id UUID
            );", conn))
        {
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        int delay = options.Value.DelayPerRecordMs;
        int milestone = Math.Max(1, recordCount / 10);

        using var reader = new StreamReader(transformedFilePath);
        using var csvReader = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true });

        int i = 0;
        await foreach (var record in csvReader.GetRecordsAsync<PersonRecord>(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (delay > 0) await Task.Delay(delay, cancellationToken);

            await using (var cmd = new NpgsqlCommand(@"
                INSERT INTO etl_users (user_id, name, email, age, status, job_id)
                VALUES (@UserId, @Name, @Email, @Age, @Status, @JobId)", conn))
            {
                cmd.Parameters.AddWithValue("UserId", record.Id);
                cmd.Parameters.AddWithValue("Name", record.Name);
                cmd.Parameters.AddWithValue("Email", record.Email);
                cmd.Parameters.AddWithValue("Age", record.Age);
                cmd.Parameters.AddWithValue("Status", record.Status);
                cmd.Parameters.AddWithValue("JobId", jobId);

                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }

            i++;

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
