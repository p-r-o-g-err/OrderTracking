using OrderTracking.Application.Models;
using OrderTracking.Domain.Enums;

namespace OrderTracking.Application.Interfaces;

public interface IOrderService
{
    Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<OrderDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<OrderDto> CreateAsync(string description, CancellationToken cancellationToken);

    Task<OrderDto?> ChangeStatusAsync(
        Guid id,
        OrderStatus status,
        CancellationToken cancellationToken);
}
