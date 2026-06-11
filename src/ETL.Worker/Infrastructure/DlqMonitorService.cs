using System.Text;
using ETL.Worker.Options;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ETL.Worker.Infrastructure;

public class DlqMonitorService : BackgroundService
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<DlqMonitorService> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    public DlqMonitorService(
        IOptions<RabbitMqOptions> options,
        ILogger<DlqMonitorService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _connection = await factory.CreateConnectionAsync(stoppingToken);
                _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);
                
                await _channel.QueueDeclareAsync("etl.jobs.dead", durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);

                await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.ReceivedAsync += async (model, ea) =>
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    using var scope = _logger.BeginScope(new Dictionary<string, object>
                    {
                        ["CorrelationId"] = ea.BasicProperties.CorrelationId ?? "Unknown",
                        ["MessageId"] = ea.BasicProperties.MessageId ?? "Unknown"
                    });

                    _logger.LogCritical("DLQ Alert: Message failed processing completely. Body: {Message}", message);

                    // Acknowledge after alerting
                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                };

                await _channel.BasicConsumeAsync(
                    queue: "etl.jobs.dead",
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "DLQ monitor connection lost. Retrying in 5s...");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
        await base.StopAsync(cancellationToken);
    }
}
