using System.ComponentModel.DataAnnotations;

namespace OrderTracking.Api.Models;

public sealed record CreateOrderRequest(
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    string Description
);