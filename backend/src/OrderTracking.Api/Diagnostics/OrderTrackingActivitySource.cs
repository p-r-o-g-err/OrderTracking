using System.Diagnostics;

namespace OrderTracking.Api.Diagnostics;

internal static class OrderTrackingActivitySource
{
    public const string Name = "OrderTracking.Api";

    public static readonly ActivitySource Instance = new(Name);
}
