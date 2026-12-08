using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OrderTracking.Application.Events;
using OrderTracking.Application.Interfaces;
using OrderTracking.Infrastructure.Persistence;

namespace OrderTracking.Infrastructure.Messaging;

public sealed class OrderStatusEventOutbox : IOrderStatusEventOutbox
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDbContext _context;
    private readonly string _topic;

    public OrderStatusEventOutbox(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _topic = configuration["Kafka:Topics:OrderStatusChanged"]
            ?? throw new InvalidOperationException(
                "Kafka topic 'Kafka:Topics:OrderStatusChanged' is not configured.");
    }

    public void Enqueue(OrderStatusChangedEvent statusChangedEvent)
    {
        var payload = JsonSerializer.Serialize(statusChangedEvent, SerializerOptions);
        var message = new OutboxMessage(
            statusChangedEvent.EventId,
            _topic,
            statusChangedEvent.OrderId.ToString("D"),
            payload,
            statusChangedEvent.ChangedAt);

        _context.OutboxMessages.Add(message);
    }
}
