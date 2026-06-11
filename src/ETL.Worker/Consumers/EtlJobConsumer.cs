using System.Text;
using System.Text.Json;
using ETL.Contracts.Events;
using ETL.Worker.Options;
using ETL.Worker.Pipeline;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ETL.Worker.Consumers;

public class EtlJobConsumer : BackgroundService
{
    private readonly RabbitMqOptions _options;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<EtlJobConsumer> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    public EtlJobConsumer(
        IOptions<RabbitMqOptions> options,
        IServiceProvider serviceProvider,
        ILogger<EtlJobConsumer> logger)
    {
        _options = options.Value;
        _serviceProvider = serviceProvider;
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

        // Note: In production, wrap this in a Polly retry policy loop for connection resilience
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _connection = await factory.CreateConnectionAsync(stoppingToken);
                _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);
                
                await _channel.ExchangeDeclareAsync("etl.jobs", ExchangeType.Direct, durable: true, cancellationToken: stoppingToken);
                await _channel.QueueDeclareAsync("etl.jobs.processing", durable: true, exclusive: false, autoDelete: false, 
                    arguments: new Dictionary<string, object?> { 
                        { "x-dead-letter-exchange", "etl.jobs.dlq" }, 
                        { "x-dead-letter-routing-key", "etl.jobs.dead" },
                        { "x-message-ttl", 86400000 }
                    }, cancellationToken: stoppingToken);
                await _channel.QueueBindAsync("etl.jobs.processing", "etl.jobs", "etl.job.requested", cancellationToken: stoppingToken);

                await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.ReceivedAsync += async (model, ea) =>
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);
                    var retryCount = GetRetryCount(ea.BasicProperties);

                    using var scope = _logger.BeginScope(new Dictionary<string, object>
                    {
                        ["CorrelationId"] = ea.BasicProperties.CorrelationId ?? "Unknown",
                        ["MessageId"] = ea.BasicProperties.MessageId ?? "Unknown",
                        ["RetryCount"] = retryCount
                    });

                    try
                    {
                        var jobEvent = JsonSerializer.Deserialize<EtlJobRequestedEvent>(message);
                        if (jobEvent is null) throw new InvalidOperationException("Deserialization failed.");

                        using var serviceScope = _serviceProvider.CreateScope();
                        var pipeline = serviceScope.ServiceProvider.GetRequiredService<IEtlPipeline>();
                        
                        await pipeline.ExecutePipelineAsync(jobEvent, stoppingToken);
                        
                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing job. RetryCount: {RetryCount}", retryCount);

                        if (retryCount >= 3)
                        {
                            _logger.LogCritical("Message exhausted retries. Sending to DLQ.");
                            await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                        }
                        else
                        {
                            // A simple delay before requeue (in real scenarios, use delayed exchanges)
                            await Task.Delay(TimeSpan.FromSeconds(2 * (retryCount + 1)), stoppingToken);
                            
                            var props = new BasicProperties
                            {
                                CorrelationId = ea.BasicProperties.CorrelationId,
                                MessageId = ea.BasicProperties.MessageId,
                                Persistent = ea.BasicProperties.Persistent,
                                Headers = ea.BasicProperties.Headers != null 
                                    ? new Dictionary<string, object?>(ea.BasicProperties.Headers) 
                                    : new Dictionary<string, object?>()
                            };
                            props.Headers["x-retry-count"] = retryCount + 1;
                            
                            await _channel.BasicPublishAsync(
                                exchange: ea.Exchange,
                                routingKey: ea.RoutingKey,
                                mandatory: true,
                                basicProperties: props,
                                body: body,
                                cancellationToken: stoppingToken);

                            await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                        }
                    }
                };

                await _channel.BasicConsumeAsync(
                    queue: "etl.jobs.processing",
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                // Wait indefinitely until cancellation is requested
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "RabbitMQ consumer connection lost. Retrying in 5 seconds...");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private static int GetRetryCount(IReadOnlyBasicProperties properties)
    {
        if (properties.Headers is not null && properties.Headers.TryGetValue("x-retry-count", out var value))
        {
            return value is int retryCount ? retryCount : 0;
        }
        return 0;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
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
        await base.StopAsync(cancellationToken);
    }
}
