using OrderTracking.Domain.Enums;

namespace OrderTracking.Application.Models;

public sealed record OrderDto(
    Guid Id,
    string OrderNumber,
    string Description,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);
