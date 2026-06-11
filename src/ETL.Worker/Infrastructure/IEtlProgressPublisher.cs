using ETL.Contracts.Events;

namespace ETL.Worker.Infrastructure;

public interface IEtlProgressPublisher
{
    Task PublishProgressAsync(EtlProgressEvent progressEvent, CancellationToken cancellationToken);
}
