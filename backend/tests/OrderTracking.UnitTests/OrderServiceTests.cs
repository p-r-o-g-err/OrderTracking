using OrderTracking.Application.Interfaces;
using OrderTracking.Application.Services;
using OrderTracking.Application.Events;
using OrderTracking.Domain.Entities;
using OrderTracking.Domain.Enums;
using OrderTracking.Domain.Exceptions;

namespace OrderTracking.UnitTests;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsOrderAndReturnsItsDetails()
    {
        var repository = new InMemoryOrderRepository();
        var service = new OrderService(repository, repository);

        var result = await service.CreateAsync("Description", CancellationToken.None);

        var savedOrder = Assert.Single(repository.Orders);
        Assert.Equal(savedOrder.Id, result.Id);
        Assert.Equal("ORD-000123", result.OrderNumber);
        Assert.Equal("Description", result.Description);
        Assert.Equal(savedOrder.Status, result.Status);
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsOrderWhenItExists()
    {
        var repository = new InMemoryOrderRepository();
        var order = new Order("ORD-123", "Description");
        repository.Orders.Add(order);
        var service = new OrderService(repository, repository);

        var result = await service.GetByIdAsync(order.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(order.Id, result.Id);
        Assert.Equal(order.OrderNumber, result.OrderNumber);
        Assert.Equal(order.Description, result.Description);
        Assert.Equal(order.Status, result.Status);
        var initialHistory = Assert.Single(result.StatusHistory);
        Assert.Equal(OrderStatus.Created, initialHistory.Status);
        Assert.Equal(order.CreatedAt, initialHistory.ChangedAt);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenOrderDoesNotExist()
    {
        var repository = new InMemoryOrderRepository();
        var service = new OrderService(repository, repository);

        var result = await service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllOrders()
    {
        var repository = new InMemoryOrderRepository();
        var firstOrder = new Order("ORD-123", "First order");
        var secondOrder = new Order("ORD-124", "Second order");
        repository.Orders.AddRange([firstOrder, secondOrder]);
        var service = new OrderService(repository, repository);

        var result = await service.GetAllAsync(CancellationToken.None);

        Assert.Collection(
            result,
            order =>
            {
                Assert.Equal(firstOrder.Id, order.Id);
                Assert.Equal(firstOrder.OrderNumber, order.OrderNumber);
                Assert.Equal(firstOrder.Description, order.Description);
            },
            order =>
            {
                Assert.Equal(secondOrder.Id, order.Id);
                Assert.Equal(secondOrder.OrderNumber, order.OrderNumber);
                Assert.Equal(secondOrder.Description, order.Description);
            });
    }

    [Fact]
    public async Task ChangeStatusAsync_UpdatesAndPersistsOrderStatus()
    {
        var repository = new InMemoryOrderRepository();
        var order = new Order("ORD-123", "Description");
        repository.Orders.Add(order);
        var service = new OrderService(repository, repository);

        var result = await service.ChangeStatusAsync(
            order.Id,
            OrderStatus.Shipped,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(OrderStatus.Shipped, result.Status);
        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.Equal(2, order.StatusHistory.Count);
        var publishedEvent = Assert.Single(repository.StatusEvents);
        Assert.Equal(order.Id, publishedEvent.OrderId);
        Assert.Equal("Shipped", publishedEvent.Status);
        Assert.Single(repository.AddedStatusHistory);
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task ChangeStatusAsync_ReturnsNullWhenOrderDoesNotExist()
    {
        var repository = new InMemoryOrderRepository();
        var service = new OrderService(repository, repository);

        var result = await service.ChangeStatusAsync(
            Guid.NewGuid(),
            OrderStatus.Shipped,
            CancellationToken.None);

        Assert.Null(result);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task ChangeStatusAsync_DoesNotSaveWhenTransitionIsInvalid()
    {
        var repository = new InMemoryOrderRepository();
        var order = new Order("ORD-123", "Description");
        repository.Orders.Add(order);
        var service = new OrderService(repository, repository);

        await Assert.ThrowsAsync<InvalidOrderStatusTransitionException>(
            () => service.ChangeStatusAsync(order.Id, OrderStatus.Delivered, CancellationToken.None));

        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Empty(repository.AddedStatusHistory);
        Assert.Empty(repository.StatusEvents);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task ChangeStatusAsync_DoesNotEnqueueEventWhenStatusIsUnchanged()
    {
        var repository = new InMemoryOrderRepository();
        var order = new Order("ORD-123", "Description");
        repository.Orders.Add(order);
        var service = new OrderService(repository, repository);

        await service.ChangeStatusAsync(order.Id, OrderStatus.Created, CancellationToken.None);

        Assert.Empty(repository.StatusEvents);
        Assert.Empty(repository.AddedStatusHistory);
        Assert.False(repository.SaveChangesCalled);
    }

    private sealed class InMemoryOrderRepository : IOrderRepository, IOrderStatusEventOutbox
    {
        public List<Order> Orders { get; } = [];
        public List<OrderStatusHistory> AddedStatusHistory { get; } = [];
        public List<OrderStatusChangedEvent> StatusEvents { get; } = [];
        public long NextOrderSequenceValue { get; set; } = 123;
        public bool SaveChangesCalled { get; private set; }

        public Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Order>>(Orders.ToArray());

        public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Orders.SingleOrDefault(order => order.Id == id));

        public Task<Order?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Orders.SingleOrDefault(order => order.Id == id));

        public Task<long> GetNextOrderSequenceValueAsync(CancellationToken cancellationToken) =>
            Task.FromResult(NextOrderSequenceValue);

        public Task AddAsync(Order order, CancellationToken cancellationToken)
        {
            Orders.Add(order);
            return Task.CompletedTask;
        }

        public void AddStatusHistory(OrderStatusHistory statusHistory) =>
            AddedStatusHistory.Add(statusHistory);

        public void Enqueue(OrderStatusChangedEvent statusChangedEvent) =>
            StatusEvents.Add(statusChangedEvent);

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCalled = true;
            return Task.CompletedTask;
        }
    }
}
