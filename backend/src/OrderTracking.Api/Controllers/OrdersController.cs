using Microsoft.AspNetCore.Mvc;
using OrderTracking.Api.Models;
using OrderTracking.Application.Interfaces;
using OrderTracking.Application.Models;

namespace OrderTracking.Api.Controllers;

/// <summary>Provides operations for creating and retrieving orders.</summary>
[ApiController]
[Route("api/orders")]
public sealed class OrdersController(
    IOrderService orderService,
    ILogger<OrdersController> logger) : ControllerBase
{
    /// <summary>Returns all orders.</summary>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var orders = await orderService.GetAllAsync(cancellationToken);
        return Ok(orders.Select(Map).ToArray());
    }

    /// <summary>Returns an order by its identifier.</summary>
    /// <param name="id">Unique identifier of the order.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    [HttpGet("{id:guid}", Name = nameof(GetByIdAsync))]
    [ProducesResponseType(typeof(OrderDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsResponse>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var order = await orderService.GetByIdAsync(id, cancellationToken);
        return order is null ? NotFound() : Ok(MapDetails(order));
    }

    /// <summary>Changes the status of an order.</summary>
    /// <param name="id">Unique identifier of the order.</param>
    /// <param name="request">The new order status.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> ChangeStatusAsync(
        Guid id,
        ChangeOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var order = await orderService.ChangeStatusAsync(id, request.Status, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        logger.LogInformation(
            "Processed status update for order {OrderId}; current status is {Status}.",
            order.Id,
            order.Status);
        return Ok(Map(order));
    }

    /// <summary>Creates a new order.</summary>
    /// <param name="request">Order description.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await orderService.CreateAsync(request.Description, cancellationToken);
        var response = Map(order);

        logger.LogInformation(
            "Created order {OrderId} with order number {OrderNumber}.",
            order.Id,
            order.OrderNumber);

        return CreatedAtRoute(nameof(GetByIdAsync), new { id = response.Id }, response);
    }

    private static OrderResponse Map(OrderDto order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.Description,
            order.Status,
            order.CreatedAt,
            order.UpdatedAt);

    private static OrderDetailsResponse MapDetails(OrderDetailsDto order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.Description,
            order.Status,
            order.CreatedAt,
            order.UpdatedAt,
            order.StatusHistory
                .Select(history => new OrderStatusHistoryResponse(history.Status, history.ChangedAt))
                .ToArray());
}
