using Microsoft.EntityFrameworkCore;
using StatsService.Data;

namespace StatsService.Messaging;

/// <summary>
/// Saves a <see cref="TodoCompletedEvent"/> as a <see cref="CompletedTodo"/> row. Scoped: the
/// consumer creates a scope (and so a fresh DbContext) for every message, like a request.
/// Kept apart from RabbitMQ (<see cref="TodoCompletedConsumer"/>) so it is easy to test.
/// </summary>
public class TodoCompletedHandler(StatsDbContext db, ILogger<TodoCompletedHandler> logger)
{
    /// <returns><c>false</c> when the event had already been saved (a duplicate delivery).</returns>
    public async Task<bool> HandleAsync(Guid eventId, TodoCompletedEvent message, CancellationToken ct)
    {
        // SQL instead of Add + SaveChanges: ON CONFLICT lets the unique index on event_id decide,
        // also when two copies are processed at the same moment, without an error in the log.
        // The {values} become SQL parameters (@p0, @p1...), not text, so no SQL injection.
        var inserted = await db.Database.ExecuteSqlAsync($"""
            INSERT INTO completed_todo (event_id, todo_id, owner_id, completed_at)
            VALUES ({eventId}, {message.TodoId}, {message.OwnerId}, {message.CompletedAt.UtcDateTime})
            ON CONFLICT (event_id) DO NOTHING
            """, ct);
        if (inserted == 0)
        {
            // At-least-once delivery: the same event again (e.g. resent by java-api's outbox relay)
            logger.LogInformation("Event {EventId} was already processed, skipping", eventId);
            return false;
        }
        return true;
    }
}
