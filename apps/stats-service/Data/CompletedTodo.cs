namespace StatsService.Data;

/// <summary>
/// One completed todo, saved from a <c>TodoCompleted</c> event of java-api
/// (<see cref="Messaging.TodoCompletedHandler"/>). The statistics are counted from these rows.
/// Table <c>completed_todo</c>.
/// </summary>
public class CompletedTodo
{
    public long Id { get; set; }

    /// <summary>
    /// ID of the event this row was saved from (AMQP <c>message_id</c>). Unique, so an event
    /// delivered twice is saved once (idempotent consumer).
    /// </summary>
    public required Guid EventId { get; set; }

    /// <summary>The todo's ID in java-api; no foreign key, the todo lives in another database.</summary>
    public required long TodoId { get; set; }

    /// <summary>Auth0 user ID of the todo's owner.</summary>
    public required string OwnerId { get; set; }

    /// <summary>When it was completed, in UTC (<c>timestamptz</c>).</summary>
    public required DateTime CompletedAt { get; set; }
}
