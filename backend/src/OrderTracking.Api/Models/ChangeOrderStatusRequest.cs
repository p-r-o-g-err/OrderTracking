using System.Text.Json.Serialization;
using OrderTracking.Domain.Enums;

namespace OrderTracking.Api.Models;

public sealed record ChangeOrderStatusRequest
{
    [JsonRequired]
    public required OrderStatus Status { get; init; }
}
