using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderTracking.Api.BackgroundServices;
using OrderTracking.Api.SeedData;
using OrderTracking.Domain.Entities;
using OrderTracking.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace OrderTracking.IntegrationTests;

public sealed class OrderLifecycleIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .WithDatabase("order_tracking_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly Dictionary<string, string?> _originalEnvironmentValues = [];
    private TestApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            _postgres.GetConnectionString());
        SetEnvironmentVariable("Kafka__BootstrapServers", "localhost:9092");
        SetEnvironmentVariable("Kafka__ConsumerGroupId", "order-tracking-integration-tests");

        _factory = new TestApplicationFactory();
        _client = _factory.CreateClient();

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        await _postgres.DisposeAsync();

        foreach (var (name, value) in _originalEnvironmentValues)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }

    [Fact]
    public async Task OrderLifecycle_PersistsStatusHistoryAndOutboxEvent()
    {
        using var createResponse = await _client.PostAsJsonAsync(
            "/api/orders",
            new { description = "Integration test order" });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        using var createdOrderJson = JsonDocument.Parse(
            await createResponse.Content.ReadAsStringAsync());
        var orderId = createdOrderJson.RootElement.GetProperty("id").GetGuid();
        var orderNumber = createdOrderJson.RootElement.GetProperty("orderNumber").GetString();
        Assert.False(string.IsNullOrWhiteSpace(orderNumber));
        Assert.Equal("Created", createdOrderJson.RootElement.GetProperty("status").GetString());

        using var getResponse = await _client.GetAsync($"/api/orders/{orderId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var getOrderJson = JsonDocument.Parse(await getResponse.Content.ReadAsStringAsync());
        Assert.Equal(orderId, getOrderJson.RootElement.GetProperty("id").GetGuid());
        var initialHistory = getOrderJson.RootElement.GetProperty("statusHistory");
        Assert.Equal(1, initialHistory.GetArrayLength());
        Assert.Equal("Created", initialHistory[0].GetProperty("status").GetString());
        Assert.True(initialHistory[0].GetProperty("changedAt").TryGetDateTimeOffset(out _));

        using var getAllResponse = await _client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.OK, getAllResponse.StatusCode);
        using var allOrdersJson = JsonDocument.Parse(await getAllResponse.Content.ReadAsStringAsync());
        Assert.Contains(
            allOrdersJson.RootElement.EnumerateArray(),
            candidate => candidate.GetProperty("id").GetGuid() == orderId);

        using var patchResponse = await _client.PatchAsJsonAsync(
            $"/api/orders/{orderId}/status",
            new { status = "Shipped" });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

        using var updatedOrderJson = JsonDocument.Parse(
            await patchResponse.Content.ReadAsStringAsync());
        Assert.Equal("Shipped", updatedOrderJson.RootElement.GetProperty("status").GetString());

        using var updatedDetailsResponse = await _client.GetAsync($"/api/orders/{orderId}");
        Assert.Equal(HttpStatusCode.OK, updatedDetailsResponse.StatusCode);
        using var updatedDetailsJson = JsonDocument.Parse(
            await updatedDetailsResponse.Content.ReadAsStringAsync());
        var updatedHistory = updatedDetailsJson.RootElement.GetProperty("statusHistory");
        Assert.Equal(2, updatedHistory.GetArrayLength());
        Assert.Equal("Created", updatedHistory[0].GetProperty("status").GetString());
        Assert.Equal("Shipped", updatedHistory[1].GetProperty("status").GetString());
        Assert.True(updatedHistory[1].GetProperty("changedAt").TryGetDateTimeOffset(out _));

        using var missingOrderResponse = await _client.GetAsync($"/api/orders/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingOrderResponse.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(candidate => candidate.StatusHistory)
            .SingleAsync(candidate => candidate.Id == orderId);
        var outboxMessage = await dbContext.OutboxMessages
            .AsNoTracking()
            .SingleAsync(message => message.MessageKey == orderId.ToString("D"));

        Assert.Equal("Shipped", order.Status.ToString());
        Assert.Equal(2, order.StatusHistory.Count);
        Assert.Equal(order.Id, order.StatusHistory.Last().OrderId);
        Assert.Equal("order-status-changed", outboxMessage.Topic);

        using var eventJson = JsonDocument.Parse(outboxMessage.Payload);
        Assert.Equal(outboxMessage.Id, eventJson.RootElement.GetProperty("eventId").GetGuid());
        Assert.Equal(orderId, eventJson.RootElement.GetProperty("orderId").GetGuid());
        Assert.Equal("Shipped", eventJson.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task DevelopmentDataSeeder_SeedsDemoOrdersOnceWithStatusHistory()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.True(await DevelopmentDataSeeder.SeedAsync(dbContext));

        var deliveredOrder = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.StatusHistory)
            .SingleAsync(order => order.OrderNumber == "DEMO-1003");

        Assert.Equal("Delivered", deliveredOrder.Status.ToString());
        Assert.Equal(3, deliveredOrder.StatusHistory.Count);
        Assert.Contains(
            deliveredOrder.StatusHistory,
            history => history.Status.ToString() == "Created");
        Assert.Contains(
            deliveredOrder.StatusHistory,
            history => history.Status.ToString() == "Shipped");
        Assert.Contains(
            deliveredOrder.StatusHistory,
            history => history.Status.ToString() == "Delivered");

        dbContext.Orders.Add(new Order("REAL-1001", "Existing user order"));
        await dbContext.SaveChangesAsync();

        Assert.False(await DevelopmentDataSeeder.SeedAsync(dbContext));
        Assert.Equal(5, await dbContext.Orders.CountAsync());
    }

    private void SetEnvironmentVariable(string name, string value)
    {
        _originalEnvironmentValues[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }

    private sealed class TestApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureTestServices(services =>
            {
                var hostedServices = services
                    .Where(descriptor =>
                        descriptor.ServiceType == typeof(IHostedService)
                        && descriptor.ImplementationType is { } implementationType
                        && (implementationType == typeof(OutboxPublisher)
                            || implementationType == typeof(OrderStatusEventConsumer)
                            || implementationType == typeof(InboxSignalRPublisher)))
                    .ToArray();

                foreach (var hostedService in hostedServices)
                {
                    services.Remove(hostedService);
                }
            });
        }
    }
}
