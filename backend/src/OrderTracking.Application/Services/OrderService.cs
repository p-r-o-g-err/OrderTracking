using OrderTracking.Application.Interfaces;
using OrderTracking.Application.Models;
using OrderTracking.Application.Exceptions;
using OrderTracking.Application.Events;
using OrderTracking.Domain.Entities;
using OrderTracking.Domain.Enums;

namespace OrderTracking.Application.Services;

public sealed class OrderService(
    IOrderRepository orderRepository,
    IOrderStatusEventOutbox statusEventOutbox) : IOrderService
{
    public async Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var orders = await orderRepository.GetAllAsync(cancellationToken);
        return orders.Select(Map).ToArray();
    }

    public async Task<OrderDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(id, cancellationToken);
        return order is null ? null : MapDetails(order);
    }

    public async Task<OrderDto> CreateAsync(string description, CancellationToken cancellationToken)
    {
        var sequenceValue = await orderRepository.GetNextOrderSequenceValueAsync(cancellationToken);
        var orderNumber = $"ORD-{sequenceValue:D6}";
        var order = new Order(orderNumber, description);

        await orderRepository.AddAsync(order, cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    public async Task<OrderDto?> ChangeStatusAsync(
        Guid id,
        OrderStatus status,
        CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var statusHistory = order.ChangeStatus(status);
        if (statusHistory is null)
        {
            return Map(order);
        }

        orderRepository.AddStatusHistory(statusHistory);
        statusEventOutbox.Enqueue(
            new OrderStatusChangedEvent(
                Guid.NewGuid(),
                order.Id,
                order.OrderNumber,
                order.Status.ToString(),
                statusHistory.ChangedAt));
        await orderRepository.SaveChangesAsync(cancellationToken);

        return Map(order);
    }

    private static OrderDto Map(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.Description,
            order.Status,
            order.CreatedAt,
            order.UpdatedAt);

    private static OrderDetailsDto MapDetails(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.Description,
            order.Status,
            order.CreatedAt,
            order.UpdatedAt,
            order.StatusHistory
                .OrderBy(history => history.ChangedAt)
                .ThenBy(history => history.Id)
                .Select(history => new OrderStatusHistoryDto(history.Status, history.ChangedAt))
                .ToArray());
}
