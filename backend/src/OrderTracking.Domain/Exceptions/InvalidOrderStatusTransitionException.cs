namespace OrderTracking.Domain.Exceptions;

public sealed class InvalidOrderStatusTransitionException : Exception
{
    public InvalidOrderStatusTransitionException(string message)
        : base(message)
    {
    }
}
