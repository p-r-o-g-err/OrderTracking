using OrderTracking.Domain.Entities;

namespace OrderTracking.Application.Interfaces;

public interface IOrderRepository
{
    Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken cancellationToken);

    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<long> GetNextOrderSequenceValueAsync(CancellationToken cancellationToken);

    Task AddAsync(Order order, CancellationToken cancellationToken);
}
