using System.Text.Json;
using OrderTracking.Application.Events;

namespace OrderTracking.UnitTests;

public class OrderStatusChangedEventTests
{
    [Fact]
    public void Serialization_PreservesEventTypeAndIdentifier()
    {
        var statusEvent = new OrderStatusChangedEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "ORD-000001",
            "Shipped",
            DateTimeOffset.UtcNow);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var payload = JsonSerializer.Serialize(statusEvent, options);
        using var document = JsonDocument.Parse(payload);

        Assert.Equal("order.status.changed.v1", document.RootElement.GetProperty("type").GetString());
        Assert.Equal(
            statusEvent.EventId,
            document.RootElement.GetProperty("eventId").GetGuid());

        var deserializedEvent = JsonSerializer.Deserialize<OrderStatusChangedEvent>(payload, options);
        Assert.NotNull(deserializedEvent);
        Assert.Equal(statusEvent.EventId, deserializedEvent.EventId);
        Assert.Equal(statusEvent.Type, deserializedEvent.Type);
    }
}
