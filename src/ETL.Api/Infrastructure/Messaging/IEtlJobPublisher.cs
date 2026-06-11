using ETL.Contracts.Events;

namespace ETL.Api.Infrastructure.Messaging;

public interface IEtlJobPublisher
{
    Task PublishJobRequestedAsync(EtlJobRequestedEvent jobEvent, CancellationToken cancellationToken);
}
