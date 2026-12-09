namespace OrderTracking.Application.Exceptions;

public sealed class OrderConcurrencyException : Exception
{
    public OrderConcurrencyException(Exception innerException)
        : base("The order was changed by another request.", innerException)
    {
    }
}
