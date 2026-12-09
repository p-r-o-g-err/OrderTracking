using OrderTracking.Domain.Entities;
using OrderTracking.Domain.Enums;
using OrderTracking.Domain.Exceptions;

namespace OrderTracking.UnitTests;

public class OrderTests
{
    [Fact]
    public void Constructor_SetsInitialValues()
    {
        var order = new Order(" ORD-123 ", " Product description ");

        Assert.NotEqual(Guid.Empty, order.Id);
        Assert.Equal("ORD-123", order.OrderNumber);
        Assert.Equal("Product description", order.Description);
        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Equal(order.CreatedAt, order.UpdatedAt);
        Assert.Equal(TimeSpan.Zero, order.CreatedAt.Offset);
        var initialHistory = Assert.Single(order.StatusHistory);
        Assert.Equal(OrderStatus.Created, initialHistory.Status);
        Assert.Equal(order.CreatedAt, initialHistory.ChangedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_RejectsMissingOrderNumber(string? orderNumber)
    {
        Assert.Throws<ArgumentException>(() => new Order(orderNumber!, "Description"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_RejectsMissingDescription(string? description)
    {
        Assert.Throws<ArgumentException>(() => new Order("ORD-123", description!));
    }

    [Fact]
    public void ChangeStatus_UpdatesStatusAndTimestamp()
    {
        var order = new Order("ORD-123", "Description");
        var createdAt = order.CreatedAt;

        order.ChangeStatus(OrderStatus.Shipped);

        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.True(order.UpdatedAt >= createdAt);
        Assert.Equal(TimeSpan.Zero, order.UpdatedAt.Offset);
        Assert.Collection(
            order.StatusHistory,
            entry => Assert.Equal(OrderStatus.Created, entry.Status),
            entry =>
            {
                Assert.Equal(OrderStatus.Shipped, entry.Status);
                Assert.Equal(order.UpdatedAt, entry.ChangedAt);
            });
    }

    [Theory]
    [InlineData(OrderStatus.Created, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Created, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]
    public void ChangeStatus_AllowsValidTransition(OrderStatus currentStatus, OrderStatus nextStatus)
    {
        var order = CreateOrderWithStatus(currentStatus);
        var previousHistoryCount = order.StatusHistory.Count;

        order.ChangeStatus(nextStatus);

        Assert.Equal(nextStatus, order.Status);
        Assert.Equal(previousHistoryCount + 1, order.StatusHistory.Count);
        var latestHistory = order.StatusHistory.Last();
        Assert.Equal(nextStatus, latestHistory.Status);
        Assert.Equal(order.UpdatedAt, latestHistory.ChangedAt);
    }

    [Theory]
    [InlineData(OrderStatus.Created, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Created)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Created)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Created)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Delivered)]
    public void ChangeStatus_RejectsInvalidTransition(OrderStatus currentStatus, OrderStatus nextStatus)
    {
        var order = CreateOrderWithStatus(currentStatus);
        var historyCount = order.StatusHistory.Count;

        Assert.Throws<InvalidOrderStatusTransitionException>(() => order.ChangeStatus(nextStatus));
        Assert.Equal(currentStatus, order.Status);
        Assert.Equal(historyCount, order.StatusHistory.Count);
    }

    [Fact]
    public void ChangeStatus_DoesNotUpdateTimestampWhenStatusIsUnchanged()
    {
        var order = new Order("ORD-123", "Description");
        var updatedAt = order.UpdatedAt;
        var historyCount = order.StatusHistory.Count;

        order.ChangeStatus(OrderStatus.Created);

        Assert.Equal(updatedAt, order.UpdatedAt);
        Assert.Equal(historyCount, order.StatusHistory.Count);
    }

    [Fact]
    public void ChangeStatus_RejectsUnknownStatus()
    {
        var order = new Order("ORD-123", "Description");

        Assert.Throws<ArgumentOutOfRangeException>(() => order.ChangeStatus((OrderStatus)999));
    }

    private static Order CreateOrderWithStatus(OrderStatus status)
    {
        var order = new Order("ORD-123", "Description");

        switch (status)
        {
            case OrderStatus.Created:
                break;
            case OrderStatus.Shipped:
                order.ChangeStatus(OrderStatus.Shipped);
                break;
            case OrderStatus.Delivered:
                order.ChangeStatus(OrderStatus.Shipped);
                order.ChangeStatus(OrderStatus.Delivered);
                break;
            case OrderStatus.Cancelled:
                order.ChangeStatus(OrderStatus.Cancelled);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, null);
        }

        return order;
    }
}
