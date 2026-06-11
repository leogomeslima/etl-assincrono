using Microsoft.AspNetCore.SignalR;

namespace ETL.Notifications.Hubs;

public class EtlProgressHub : Hub<IEtlProgressClient>
{
    public async Task SubscribeToJob(string jobId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"job:{jobId}");
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // Ao desconectar, o SignalR remove automaticamente de todos os grupos.
        // O override aqui serve para hooks customizados caso necessário no futuro.
        await base.OnDisconnectedAsync(exception);
    }
}
