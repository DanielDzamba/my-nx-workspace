namespace StatsService.Messaging;

/// <summary>
/// A todo was marked as completed in java-api. This service's own copy of the message contract
/// (java-api: <c>messaging/TodoCompletedEvent</c>, docs/java-api/messaging.md). Services share no
/// code, only the JSON shape, so it changes additively and a consumer ignores unknown fields.
/// The event ID is not part of the body: it travels as the AMQP <c>message_id</c> property.
/// </summary>
public record TodoCompletedEvent(long TodoId, string OwnerId, string? Title, DateTimeOffset CompletedAt)
{
    /// <summary>Event type, used as the routing key on the <c>todo.events</c> exchange.</summary>
    public const string Type = "todo.completed";
}
