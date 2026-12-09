using Microsoft.EntityFrameworkCore;
using Npgsql;
using OrderTracking.Application.Exceptions;
using OrderTracking.Application.Interfaces;
using OrderTracking.Domain.Entities;
using OrderTracking.Infrastructure.Persistence;

namespace OrderTracking.Infrastructure.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _context;

    public OrderRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken cancellationToken) =>
        await _context.Orders
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .ThenBy(order => order.Id)
            .ToListAsync(cancellationToken);

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await _context.Orders
            .AsNoTracking()
            .Include(order => order.StatusHistory)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<Order?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _context.Orders.SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

    public async Task<long> GetNextOrderSequenceValueAsync(CancellationToken cancellationToken)
    {
        var sequenceValues = await _context.Database
            .SqlQueryRaw<long>("SELECT nextval('public.order_number_sequence') AS \"Value\"")
            .ToListAsync(cancellationToken);

        return sequenceValues.Single();
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken) =>
        await _context.Orders.AddAsync(order, cancellationToken);

    public void AddStatusHistory(OrderStatusHistory statusHistory) =>
        _context.Add(statusHistory);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new OrderConcurrencyException(exception);
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_Orders_OrderNumber"
            })
        {
            throw new OrderNumberAlreadyExistsException(exception);
        }
    }
}
