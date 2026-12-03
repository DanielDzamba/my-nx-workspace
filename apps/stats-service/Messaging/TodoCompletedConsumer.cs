using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace StatsService.Messaging;

/// <summary>
/// Reads <c>todo.completed</c> events from RabbitMQ for as long as the app runs and hands each one
/// to <see cref="TodoCompletedHandler"/>. Spring equivalent: a <c>@RabbitListener</c> plus the queue
/// declarations of notification-service's MessagingConfig.
/// <code>
/// java-api ──"todo.completed"──► todo.events ──► stats.todo-completed ──► this consumer
///                                                     │ rejected (unreadable, or failed 4 times)
///                                                     ▼
///                                   (default exchange) ──► stats.todo-completed.dlq
/// </code>
/// A message is acknowledged (removed from the queue) only after the row is saved, so it is
/// delivered again if the app dies in between (at-least-once; the handler is idempotent).
/// </summary>
public class TodoCompletedConsumer(
    IConfiguration configuration,
    IServiceScopeFactory scopes,
    ILogger<TodoCompletedConsumer> logger) : BackgroundService
{
    /// <summary>Exchange of java-api for all events about todos; the routing key is the event type.</summary>
    public const string Exchange = "todo.events";

    public const string Queue = "stats.todo-completed";

    /// <summary>Messages the consumer gave up on land here for a human to look at.</summary>
    public const string DeadLetterQueue = Queue + ".dlq";

    /// <summary>Waits between the attempts to process a message (like Spring's retry 1, 2, 4 s).</summary>
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)];

    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    // camelCase JSON like java-api's; a missing or null required field makes the message unreadable
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var uri = configuration.GetConnectionString("RabbitMq");
        if (string.IsNullOrEmpty(uri))
        {
            logger.LogWarning("ConnectionStrings:RabbitMq is not set, todo.completed events are not consumed");
            return;
        }

        var factory = new ConnectionFactory { Uri = new Uri(uri), ClientProvidedName = "stats-service" };
        // Retry the first connection: the broker may start after this app. Once connected, the
        // client reconnects by itself (automatic recovery) and declares the queues again.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await DeclareTopologyAsync(channel, stoppingToken);
                // At most 10 unacknowledged messages at a time on this consumer
                await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += (_, delivery) => OnMessageAsync(channel, delivery, stoppingToken);
                await channel.BasicConsumeAsync(Queue, autoAck: false, consumer, stoppingToken);
                logger.LogInformation("Consuming {Queue}", Queue);

                // Messages arrive on the client's own tasks; this one only keeps the connection open
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // The app is stopping
            }
            catch (Exception e)
            {
                logger.LogWarning(e, "RabbitMQ is not reachable, trying again in {Delay}", ReconnectDelay);
                try
                {
                    await Task.Delay(ReconnectDelay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // The app is stopping
                }
            }
        }
    }

    /// <summary>
    /// The consumer declares its own queues; java-api only knows the exchange. Declaring an existing
    /// exchange or queue with the same settings does nothing, so both services may declare it.
    /// </summary>
    private static async Task DeclareTopologyAsync(IChannel channel, CancellationToken ct)
    {
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.QueueDeclareAsync(DeadLetterQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                // A rejected message goes to the DLQ through the default exchange
                ["x-dead-letter-exchange"] = "",
                ["x-dead-letter-routing-key"] = DeadLetterQueue,
            },
            cancellationToken: ct);
        await channel.QueueBindAsync(Queue, Exchange, TodoCompletedEvent.Type, cancellationToken: ct);
    }

    private async Task OnMessageAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken ct)
    {
        var messageId = delivery.BasicProperties.MessageId;
        if (!Guid.TryParse(messageId, out var eventId) || !TryRead(delivery.Body, out var message))
        {
            // Retrying cannot fix an unreadable message (a "poison message"), so it goes to the DLQ now
            logger.LogError("Message {MessageId} is unreadable, moving it to {Queue}", messageId, DeadLetterQueue);
            await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, ct);
            return;
        }

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                // A fresh scope, and so a fresh DbContext, for every attempt (like a request)
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<TodoCompletedHandler>().HandleAsync(eventId, message, ct);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, ct);
                return;
            }
            catch (Exception e) when (attempt < RetryDelays.Length && !ct.IsCancellationRequested)
            {
                logger.LogWarning(e, "Processing event {EventId} failed, trying again in {Delay}", eventId, RetryDelays[attempt]);
                await Task.Delay(RetryDelays[attempt], ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                logger.LogError(e, "Giving up on event {EventId}, moving it to {Queue}", eventId, DeadLetterQueue);
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, ct);
                return;
            }
        }
    }

    private static bool TryRead(ReadOnlyMemory<byte> body, [NotNullWhen(true)] out TodoCompletedEvent? message)
    {
        try
        {
            message = JsonSerializer.Deserialize<TodoCompletedEvent>(body.Span, Json);
            return message is not null;
        }
        catch (JsonException)
        {
            message = null;
            return false;
        }
    }
}
