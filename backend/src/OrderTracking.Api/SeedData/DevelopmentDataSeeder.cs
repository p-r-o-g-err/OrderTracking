using Microsoft.EntityFrameworkCore;
using OrderTracking.Domain.Entities;
using OrderTracking.Domain.Enums;
using OrderTracking.Infrastructure.Persistence;

namespace OrderTracking.Api.SeedData;

public static class DevelopmentDataSeeder
{
    public static async Task<bool> SeedAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (await dbContext.Orders.AnyAsync(cancellationToken))
        {
            return false;
        }

        var orders = new[]
        {
            CreateOrder(
                "DEMO-1001",
                "Wireless headphones - preparing for shipment"),
            CreateOrder(
                "DEMO-1002",
                "Mechanical keyboard - shipped",
                OrderStatus.Shipped),
            CreateOrder(
                "DEMO-1003",
                "USB-C docking station - delivered",
                OrderStatus.Shipped,
                OrderStatus.Delivered),
            CreateOrder(
                "DEMO-1004",
                "4K monitor - delivery cancelled",
                OrderStatus.Cancelled)
        };

        await dbContext.Orders.AddRangeAsync(orders, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static Order CreateOrder(
        string orderNumber,
        string description,
        params OrderStatus[] subsequentStatuses)
    {
        var order = new Order(orderNumber, description);

        foreach (var status in subsequentStatuses)
        {
            order.ChangeStatus(status);
        }

        return order;
    }
}
