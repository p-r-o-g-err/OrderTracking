using OrderTracking.Domain.Enums;

namespace OrderTracking.Api.Models;

public sealed record OrderResponse(
    Guid Id,
    string OrderNumber,
    string Description,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);
