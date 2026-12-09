using OrderTracking.Domain.Enums;

namespace OrderTracking.Api.Models;

public sealed record OrderStatusHistoryResponse(
    OrderStatus Status,
    DateTimeOffset ChangedAt
);
