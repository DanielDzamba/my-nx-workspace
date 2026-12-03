using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using StatsService.Data;
using StatsService.Messaging;

namespace StatsService.Tests;

/// <summary>
/// The way of an event: published to the real RabbitMQ exactly as java-api's outbox relay does it
/// (exchange todo.events, routing key todo.completed, event ID as message_id, JSON body), read by
/// the running <see cref="TodoCompletedConsumer"/>, saved to the real PostgreSQL.
/// Java equivalent: NotificationFlowTests in notification-service.
/// </summary>
[Collection(StatsServiceCollection.Name)]
public class TodoCompletedFlowTests(StatsServiceFixture app) : IAsyncLifetime
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private IConnection _connection = null!;

    private IChannel _channel = null!;

    public async Task InitializeAsync()
    {
        await app.ResetDatabaseAsync(); // also starts the app, and with it the consumer
        _connection = await new ConnectionFactory { Uri = new Uri(app.RabbitMqUri) }.CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();
        // The consumer declares its queue once connected; a message published before that is lost
        await WaitUntilAsync(QueueExistsAsync);
        await _channel.QueuePurgeAsync(TodoCompletedConsumer.DeadLetterQueue);
    }

    public async Task DisposeAsync()
    {
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Event_IsSavedAsACompletedTodo()
    {
        var eventId = Guid.NewGuid();

        await PublishAsync(eventId.ToString(),
            """{"todoId":5,"ownerId":"auth0|alice","title":"Buy milk","completedAt":"2026-12-03T10:15:30.123456Z"}""");

        var saved = await WaitForRowsAsync(1);
        var row = Assert.Single(saved);
        Assert.Equal(eventId, row.EventId);
        Assert.Equal(5, row.TodoId);
        Assert.Equal(TestUsers.Alice, row.OwnerId);
        Assert.Equal(new DateTime(2026, 12, 3, 10, 15, 30, 123, 456, DateTimeKind.Utc), row.CompletedAt);
    }

    [Fact]
    public async Task SameEventTwice_IsSavedOnce()
    {
        var eventId = Guid.NewGuid().ToString();
        const string body = """{"todoId":5,"ownerId":"auth0|alice","title":"Buy milk","completedAt":"2026-12-03T10:15:30Z"}""";

        await PublishAsync(eventId, body);
        await PublishAsync(eventId, body);
        // Messages are processed in order: once this one is saved, the duplicate has been handled
        await PublishAsync(Guid.NewGuid().ToString(),
            """{"todoId":6,"ownerId":"auth0|alice","title":"Marker","completedAt":"2026-12-03T10:16:00Z"}""");

        var saved = await WaitForRowsAsync(2);
        Assert.Equal([5L, 6L], saved.Select(row => row.TodoId).Order());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"todoId":5,"title":"No owner","completedAt":"2026-12-03T10:15:30Z"}""")]
    [InlineData("""{"todoId":5,"ownerId":null,"title":"Null owner","completedAt":"2026-12-03T10:15:30Z"}""")]
    public async Task UnreadableMessage_GoesToTheDeadLetterQueue(string body)
    {
        await PublishAsync(Guid.NewGuid().ToString(), body);

        var deadLetter = await WaitUntilAsync(() => _channel.BasicGetAsync(TodoCompletedConsumer.DeadLetterQueue, autoAck: true));
        Assert.Equal(body, Encoding.UTF8.GetString(deadLetter.Body.Span));
        Assert.Empty(await RowsAsync());
    }

    [Fact]
    public async Task MessageWithoutAnEventId_GoesToTheDeadLetterQueue()
    {
        await PublishAsync("not-a-uuid",
            """{"todoId":5,"ownerId":"auth0|alice","title":"Buy milk","completedAt":"2026-12-03T10:15:30Z"}""");

        var deadLetter = await WaitUntilAsync(() => _channel.BasicGetAsync(TodoCompletedConsumer.DeadLetterQueue, autoAck: true));
        Assert.Equal("not-a-uuid", deadLetter.BasicProperties.MessageId);
    }

    private async Task PublishAsync(string messageId, string body)
    {
        var properties = new BasicProperties
        {
            MessageId = messageId,
            ContentType = "application/json",
            Persistent = true,
        };
        await _channel.BasicPublishAsync(TodoCompletedConsumer.Exchange, TodoCompletedEvent.Type,
            mandatory: true, properties, Encoding.UTF8.GetBytes(body));
    }

    private async Task<List<CompletedTodo>> RowsAsync()
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<StatsDbContext>().CompletedTodos.AsNoTracking().ToListAsync();
    }

    private Task<List<CompletedTodo>> WaitForRowsAsync(int count) =>
        WaitUntilAsync(async () => await RowsAsync() is { } rows && rows.Count >= count ? rows : null);

    private async Task<bool?> QueueExistsAsync()
    {
        try
        {
            // A passive declare fails (and closes its channel) when the queue does not exist
            await using var channel = await _connection.CreateChannelAsync();
            await channel.QueueDeclarePassiveAsync(TodoCompletedConsumer.Queue);
            return true;
        }
        catch (OperationInterruptedException)
        {
            return null;
        }
    }

    /// <summary>Asks again every 100 ms until there is an answer (asynchronous processing).</summary>
    private static async Task<T> WaitUntilAsync<T>(Func<Task<T?>> attempt)
    {
        var deadline = DateTime.UtcNow + Timeout;
        while (true)
        {
            if (await attempt() is { } result)
            {
                return result;
            }
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"No result within {Timeout}");
            }
            await Task.Delay(100);
        }
    }
}
