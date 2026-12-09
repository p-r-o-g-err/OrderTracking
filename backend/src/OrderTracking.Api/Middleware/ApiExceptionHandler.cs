using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OrderTracking.Application.Exceptions;
using OrderTracking.Domain.Exceptions;

namespace OrderTracking.Api.Middleware;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ArgumentException =>
                (StatusCodes.Status400BadRequest, "Invalid request", "The request contains invalid values."),
            OrderNumberAlreadyExistsException =>
                (StatusCodes.Status409Conflict, "Conflict", "An order with this order number already exists."),
            OrderConcurrencyException =>
                (StatusCodes.Status409Conflict, "Conflict", "The order was changed by another request. Reload it and try again."),
            InvalidOrderStatusTransitionException =>
                (StatusCodes.Status409Conflict, "Conflict", "The requested status transition is not allowed."),
            _ => (0, null, null)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Request failed with status code {StatusCode}.", statusCode);
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";
        await JsonSerializer.SerializeAsync(
            httpContext.Response.Body,
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            },
            cancellationToken: cancellationToken);

        return true;
    }
}
