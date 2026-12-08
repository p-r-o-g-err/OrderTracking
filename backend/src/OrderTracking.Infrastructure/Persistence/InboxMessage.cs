namespace OrderTracking.Infrastructure.Persistence;

public sealed class InboxMessage
{
    public InboxMessage(Guid eventId, Guid orderId, string payload, DateTimeOffset receivedAt)
    {
        EventId = eventId;
        OrderId = orderId;
        Payload = payload;
        ReceivedAt = receivedAt;
    }

    public Guid EventId { get; private set; }
    public Guid OrderId { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public DateTimeOffset ReceivedAt { get; private set; }
    public DateTimeOffset? NotifiedAt { get; private set; }
    public DateTimeOffset? NextAttemptAt { get; private set; }
    public int AttemptCount { get; private set; }
    public string? LastError { get; private set; }

    public void MarkNotified(DateTimeOffset notifiedAt)
    {
        NotifiedAt = notifiedAt;
        NextAttemptAt = null;
        LastError = null;
    }

    public DateTimeOffset ScheduleRetry(DateTimeOffset failedAt, string error)
    {
        AttemptCount++;
        var retryDelaySeconds = Math.Min(Math.Pow(2, AttemptCount), 300);
        NextAttemptAt = failedAt.AddSeconds(retryDelaySeconds);
        LastError = error.Length <= 2000 ? error : error[..2000];

        return NextAttemptAt.Value;
    }
}
