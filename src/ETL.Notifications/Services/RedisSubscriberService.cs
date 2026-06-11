using System.Text.Json;
using ETL.Contracts.Events;
using ETL.Notifications.Hubs;
using Microsoft.AspNetCore.SignalR;
using StackExchange.Redis;

namespace ETL.Notifications.Services;

public class RedisSubscriberService : BackgroundService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IHubContext<EtlProgressHub, IEtlProgressClient> _hubContext;
    private readonly ILogger<RedisSubscriberService> _logger;

    public RedisSubscriberService(
        IConnectionMultiplexer redis,
        IHubContext<EtlProgressHub, IEtlProgressClient> hubContext,
        ILogger<RedisSubscriberService> logger)
    {
        _redis = redis;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var pubSub = _redis.GetSubscriber();

                await pubSub.SubscribeAsync(RedisChannel.Pattern("etl:progress:*"), async (channel, message) =>
                {
                    try
                    {
                        if (message.IsNullOrEmpty) return;

                        var options = new JsonSerializerOptions { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
                        var progressEvent = JsonSerializer.Deserialize<EtlProgressEvent>(message.ToString(), options);
                        if (progressEvent is null) return;

                        var groupName = $"job:{progressEvent.JobId}";
                        await _hubContext.Clients.Group(groupName).ReceiveJobProgress(progressEvent);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing Redis message from channel {Channel}", channel);
                    }
                });

                _logger.LogInformation("Subscribed to Redis pattern 'etl:progress:*'");

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Redis connection lost in subscriber. Retrying in 5 seconds...");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }
}
