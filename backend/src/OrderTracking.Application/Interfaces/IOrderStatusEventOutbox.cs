using OrderTracking.Application.Events;

namespace OrderTracking.Application.Interfaces;

public interface IOrderStatusEventOutbox
{
    void Enqueue(OrderStatusChangedEvent statusChangedEvent);
}
