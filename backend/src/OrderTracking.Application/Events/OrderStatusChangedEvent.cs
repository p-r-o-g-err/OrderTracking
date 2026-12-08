namespace OrderTracking.Application.Events;

public sealed record OrderStatusChangedEvent
{
    public Guid EventId { get; init; }
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; }
    public string Status { get; init; }
    public DateTimeOffset ChangedAt { get; init; }

    public string Type { get; init; } = "order.status.changed.v1";

    public OrderStatusChangedEvent(
        Guid eventId,
        Guid orderId,
        string orderNumber,
        string status,
        DateTimeOffset changedAt)
    {
        EventId = eventId;
        OrderId = orderId;
        OrderNumber = orderNumber;
        Status = status;
        ChangedAt = changedAt;
    }
}