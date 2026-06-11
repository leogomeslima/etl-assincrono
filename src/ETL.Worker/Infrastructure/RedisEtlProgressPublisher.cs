using System.Text.Json;
using ETL.Contracts.Events;
using ETL.Worker.Options;
using Microsoft.Extensions.Options;
using Npgsql;
using StackExchange.Redis;

namespace ETL.Worker.Infrastructure;

public class RedisEtlProgressPublisher : IEtlProgressPublisher, IAsyncDisposable
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IOptions<PostgresOptions> _postgresOptions;
    private readonly ILogger<RedisEtlProgressPublisher> _logger;
    private readonly string _postgresConnectionString;

    public RedisEtlProgressPublisher(
        IConnectionMultiplexer redis, 
        IOptions<PostgresOptions> postgresOptions,
        ILogger<RedisEtlProgressPublisher> logger)
    {
        _redis = redis;
        _postgresOptions = postgresOptions;
        _logger = logger;
        _postgresConnectionString = _postgresOptions.Value.ConnectionString;
    }

    public async Task PublishProgressAsync(EtlProgressEvent progressEvent, CancellationToken cancellationToken)
    {
        var db = _redis.GetDatabase();
        var pubSub = _redis.GetSubscriber();

        var options = new JsonSerializerOptions { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
        var json = JsonSerializer.Serialize(progressEvent, options);

        // Publish to Pub/Sub
        await pubSub.PublishAsync(RedisChannel.Literal($"etl:progress:{progressEvent.JobId}"), json);

        // Atualiza o estado no Hash (TTL 24h)
        var hashKey = $"etl:job:{progressEvent.JobId}";
        await db.HashSetAsync(hashKey, new[]
        {
            new HashEntry("Status", progressEvent.Status.ToString()),
            new HashEntry("ProgressPercent", (double)progressEvent.ProgressPercent),
            new HashEntry("ProcessedRecords", progressEvent.ProcessedRecords),
            new HashEntry("UpdatedAt", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
        });
        await db.KeyExpireAsync(hashKey, TimeSpan.FromHours(24));

        // Persist to Postgres for audit
        await PersistToDatabaseAsync(progressEvent, cancellationToken);
    }

    private async Task PersistToDatabaseAsync(EtlProgressEvent evt, CancellationToken cancellationToken)
    {
        try
        {
            const string sql = """
                INSERT INTO job_progress_events 
                (job_id, status, progress_percent, processed_records, current_batch, total_batches, elapsed_ms, error_message)
                VALUES (@JobId, @Status, @ProgressPercent, @ProcessedRecords, @CurrentBatch, @TotalBatches, @ElapsedMs, @ErrorMessage);
                
                UPDATE etl_jobs SET status = @Status, updated_at = NOW() 
                WHERE id = @JobId;
            """;

            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var cmd = new NpgsqlCommand(sql, connection);
            
            cmd.Parameters.AddWithValue("JobId", evt.JobId);
            cmd.Parameters.AddWithValue("Status", evt.Status.ToString());
            cmd.Parameters.AddWithValue("ProgressPercent", evt.ProgressPercent);
            cmd.Parameters.AddWithValue("ProcessedRecords", evt.ProcessedRecords);
            cmd.Parameters.AddWithValue("CurrentBatch", evt.CurrentBatch);
            cmd.Parameters.AddWithValue("TotalBatches", evt.TotalBatches);
            cmd.Parameters.AddWithValue("ElapsedMs", evt.ElapsedMs);
            cmd.Parameters.AddWithValue("ErrorMessage", (object?)evt.ErrorMessage ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist progress event for JobId {JobId}", evt.JobId);
        }
    }

    public async ValueTask DisposeAsync()
    {
        // ConnectionMultiplexer is injected as singleton, we don't dispose it here
        await ValueTask.CompletedTask;
    }
}
