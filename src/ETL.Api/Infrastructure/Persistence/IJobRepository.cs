using ETL.Api.Models;

namespace ETL.Api.Infrastructure.Persistence;

public interface IJobRepository
{
    Task CreateJobAsync(Guid jobId, string correlationId, EtlJobStartRequest request, CancellationToken cancellationToken);
    Task<EtlJobStatusResponse?> GetJobAsync(Guid jobId, CancellationToken cancellationToken);
}
