using OrderTracking.Application.Models;

namespace OrderTracking.Application.Interfaces;

public interface IOrderService
{
    Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<OrderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<OrderDto> CreateAsync(string description, CancellationToken cancellationToken);
}
