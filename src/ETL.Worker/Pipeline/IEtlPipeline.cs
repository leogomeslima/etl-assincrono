using ETL.Contracts.Events;

namespace ETL.Worker.Pipeline;

public interface IEtlPipeline
{
    Task ExecutePipelineAsync(EtlJobRequestedEvent request, CancellationToken cancellationToken);
}
