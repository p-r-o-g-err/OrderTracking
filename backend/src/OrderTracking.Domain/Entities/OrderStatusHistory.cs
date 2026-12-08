using OrderTracking.Domain.Enums;

namespace OrderTracking.Domain.Entities;

public class OrderStatusHistory
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }

    private OrderStatusHistory()
    {
    }

    internal OrderStatusHistory(Guid orderId, OrderStatus status, DateTimeOffset changedAt)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        Status = status;
        ChangedAt = changedAt;
    }
}
