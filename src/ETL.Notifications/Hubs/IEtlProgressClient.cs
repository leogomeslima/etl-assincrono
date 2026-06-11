using ETL.Contracts.Events;

namespace ETL.Notifications.Hubs;

public interface IEtlProgressClient
{
    Task ReceiveJobProgress(EtlProgressEvent progress);
}
