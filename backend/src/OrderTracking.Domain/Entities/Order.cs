using OrderTracking.Domain.Enums;
using OrderTracking.Domain.Exceptions;

namespace OrderTracking.Domain.Entities;

public class Order
{
    private readonly List<OrderStatusHistory> _statusHistory = [];

    public Guid Id { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    private Order() { }

    public Order(string orderNumber, string description)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            throw new ArgumentException("Order number is required.", nameof(orderNumber));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Description is required.", nameof(description));
        }

        Id = Guid.NewGuid();
        OrderNumber = orderNumber.Trim();
        Description = description.Trim();
        Status = OrderStatus.Created;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
        _statusHistory.Add(new OrderStatusHistory(Id, Status, CreatedAt));
    }

    public OrderStatusHistory? ChangeStatus(OrderStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown order status.");
        }

        if (Status == status)
        {
            return null;
        }

        var isAllowedTransition = Status switch
        {
            OrderStatus.Created => status is OrderStatus.Shipped or OrderStatus.Cancelled,
            OrderStatus.Shipped => status is OrderStatus.Delivered or OrderStatus.Cancelled,
            OrderStatus.Delivered or OrderStatus.Cancelled => false,
            _ => false
        };

        if (!isAllowedTransition)
        {
            throw new InvalidOrderStatusTransitionException(
                $"Cannot change order status from {Status} to {status}.");
        }

        var changedAt = DateTimeOffset.UtcNow;
        var statusHistory = new OrderStatusHistory(Id, status, changedAt);
        _statusHistory.Add(statusHistory);
        Status = status;
        UpdatedAt = changedAt;
        return statusHistory;
    }
}
