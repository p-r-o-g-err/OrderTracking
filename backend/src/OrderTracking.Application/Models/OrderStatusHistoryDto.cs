using OrderTracking.Domain.Enums;

namespace OrderTracking.Application.Models;

public sealed record OrderStatusHistoryDto(
    OrderStatus Status,
    DateTimeOffset ChangedAt
);
