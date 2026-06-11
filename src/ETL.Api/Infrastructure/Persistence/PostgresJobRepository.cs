using Dapper;
using ETL.Api.Models;
using ETL.Api.Options;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ETL.Api.Infrastructure.Persistence;

public class PostgresJobRepository(IOptions<PostgresOptions> options) : IJobRepository
{
    private readonly string _connectionString = options.Value.ConnectionString;

    public async Task CreateJobAsync(Guid jobId, string correlationId, EtlJobStartRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO etl_jobs (id, correlation_id, target_database, record_count, batch_size, status)
            VALUES (@Id, @CorrelationId, @TargetDatabase, @RecordCount, @BatchSize, 'Queued');
        """;

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        
        await connection.ExecuteAsync(sql, new
        {
            Id = jobId,
            CorrelationId = correlationId,
            request.TargetDatabase,
            request.RecordCount,
            request.BatchSize
        });
    }

    public async Task<EtlJobStatusResponse?> GetJobAsync(Guid jobId, CancellationToken cancellationToken)
    {
        const string jobSql = """
            SELECT id as JobId, target_database as TargetDatabase, record_count as RecordCount, 
                   batch_size as BatchSize, status as Status, created_at as CreatedAt, 
                   updated_at as UpdatedAt, completed_at as CompletedAt
            FROM etl_jobs
            WHERE id = @Id;
        """;

        const string eventsSql = """
            SELECT status as Status, progress_percent as ProgressPercent, processed_records as ProcessedRecords,
                   elapsed_ms as ElapsedMs, error_message as ErrorMessage, recorded_at as RecordedAt
            FROM job_progress_events
            WHERE job_id = @Id
            ORDER BY recorded_at ASC;
        """;

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var job = await connection.QuerySingleOrDefaultAsync<EtlJobStatusResponse>(jobSql, new { Id = jobId });
        if (job is null) return null;

        var events = await connection.QueryAsync<EtlJobEventResponse>(eventsSql, new { Id = jobId });
        
        return job with { Events = events.ToList() };
    }
}
