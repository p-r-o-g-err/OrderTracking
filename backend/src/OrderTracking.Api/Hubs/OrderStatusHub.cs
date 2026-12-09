using Microsoft.AspNetCore.SignalR;

namespace OrderTracking.Api.Hubs;

public sealed class OrderStatusHub : Hub
{
    public const string OrdersGroupName = "orders";

    public Task SubscribeToOrders() =>
        Groups.AddToGroupAsync(Context.ConnectionId, OrdersGroupName);

    public Task SubscribeToOrder(Guid orderId)
    {
        if (orderId == Guid.Empty)
        {
            throw new HubException("A valid order ID is required.");
        }

        return Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(orderId));
    }

    public Task UnsubscribeFromOrder(Guid orderId)
    {
        if (orderId == Guid.Empty)
        {
            throw new HubException("A valid order ID is required.");
        }

        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GetGroupName(orderId));
    }

    public static string GetGroupName(Guid orderId) => $"order:{orderId:D}";
}
