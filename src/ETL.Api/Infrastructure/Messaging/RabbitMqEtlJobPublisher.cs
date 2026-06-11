using System.Text.Json;
using ETL.Api.Options;
using ETL.Contracts.Events;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace ETL.Api.Infrastructure.Messaging;

public class RabbitMqEtlJobPublisher : IEtlJobPublisher, IAsyncDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqEtlJobPublisher> _logger;
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    public RabbitMqEtlJobPublisher(IOptions<RabbitMqOptions> options, ILogger<RabbitMqEtlJobPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    private async Task EnsureConnectionAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) return;

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_channel is not null) return;

            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await _channel.ExchangeDeclareAsync("etl.jobs", ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);

            // Declare exchanges and queues (Idempotent)
            await _channel.ExchangeDeclareAsync(
                exchange: "etl.jobs.dlq",
                type: ExchangeType.Direct,
                durable: true,
                cancellationToken: cancellationToken);

            await _channel.QueueDeclareAsync(
                queue: "etl.jobs.dead",
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await _channel.QueueBindAsync(
                queue: "etl.jobs.dead",
                exchange: "etl.jobs.dlq",
                routingKey: "etl.jobs.dead",
                cancellationToken: cancellationToken);

            await _channel.ExchangeDeclareAsync(
                exchange: "etl.jobs",
                type: ExchangeType.Direct,
                durable: true,
                cancellationToken: cancellationToken);

            var queueArgs = new Dictionary<string, object?>
            {
                { "x-dead-letter-exchange", "etl.jobs.dlq" },
                { "x-dead-letter-routing-key", "etl.jobs.dead" },
                { "x-message-ttl", 86400000 } // 24h
            };

            await _channel.QueueDeclareAsync(
                queue: "etl.jobs.processing",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: queueArgs,
                cancellationToken: cancellationToken);

            await _channel.QueueBindAsync(
                queue: "etl.jobs.processing",
                exchange: "etl.jobs",
                routingKey: "etl.job.requested",
                cancellationToken: cancellationToken);
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async Task PublishJobRequestedAsync(EtlJobRequestedEvent jobEvent, CancellationToken cancellationToken)
    {
        await EnsureConnectionAsync(cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(jobEvent);
        var props = new BasicProperties
        {
            Persistent = true,
            CorrelationId = jobEvent.CorrelationId,
            MessageId = Guid.NewGuid().ToString()
        };

        await _channel!.BasicPublishAsync(
            exchange: "etl.jobs",
            routingKey: "etl.job.requested",
            mandatory: true,
            basicProperties: props,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Event EtlJobRequestedEvent published to RabbitMQ for JobId {JobId}", jobEvent.JobId);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync();
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }
        
        _connectionLock.Dispose();
        GC.SuppressFinalize(this);
    }
}
