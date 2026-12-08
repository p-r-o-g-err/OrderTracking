namespace OrderTracking.Application.Exceptions;

public sealed class OrderNumberAlreadyExistsException : Exception
{
    public OrderNumberAlreadyExistsException()
        : base("An order with this order number already exists.")
    {
    }

    public OrderNumberAlreadyExistsException(Exception innerException)
        : base("An order with this order number already exists.", innerException)
    {
    }
}
