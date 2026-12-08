namespace OrderTracking.Infrastructure.Persistence;

public sealed class OutboxMessage
{
    public OutboxMessage(
        Guid id,
        string topic,
        string messageKey,
        string payload,
        DateTimeOffset createdAt)
    {
        Id = id;
        Topic = topic;
        MessageKey = messageKey;
        Payload = payload;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Topic { get; private set; } = string.Empty;
    public string MessageKey { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? NextAttemptAt { get; private set; }
    public int AttemptCount { get; private set; }
    public string? LastError { get; private set; }

    public void MarkPublished(DateTimeOffset publishedAt)
    {
        PublishedAt = publishedAt;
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
