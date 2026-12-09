using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using OrderTracking.Api.Hubs;
using OrderTracking.Application.Events;
using OrderTracking.Infrastructure.Persistence;

namespace OrderTracking.Api.BackgroundServices;

public sealed class InboxSignalRPublisher(
    IServiceScopeFactory scopeFactory,
    IHubContext<OrderStatusHub> hubContext,
    ILogger<InboxSignalRPublisher> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(2);

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var foundMessages = await NotifyBatchAsync(stoppingToken);
                if (!foundMessages)
                {
                    await Task.Delay(PollInterval, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Inbox SignalR dispatch failed; retrying in {RetryInterval}.",
                    RetryInterval);
                await Task.Delay(RetryInterval, stoppingToken);
            }
        }
    }

    private async Task<bool> NotifyBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var dueAt = DateTimeOffset.UtcNow;
        var messages = await context.InboxMessages
            .FromSqlInterpolated($"""
                SELECT * FROM "InboxMessages"
                WHERE "NotifiedAt" IS NULL
                  AND ("NextAttemptAt" IS NULL OR "NextAttemptAt" <= {dueAt})
                ORDER BY "ReceivedAt", "EventId"
                LIMIT {BatchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        foreach (var message in messages)
        {
            try
            {
                var statusChangedEvent =
                    JsonSerializer.Deserialize<OrderStatusChangedEvent>(message.Payload, SerializerOptions)
                    ?? throw new JsonException("Inbox payload contains an empty event.");

                await hubContext.Clients
                    .Groups([
                        OrderStatusHub.GetGroupName(message.OrderId),
                        OrderStatusHub.OrdersGroupName
                    ])
                    .SendAsync("OrderStatusChanged", statusChangedEvent, cancellationToken);

                logger.LogInformation(
                    "Dispatched order status event {EventId} for order {OrderId} with status {Status} to SignalR.",
                    statusChangedEvent.EventId,
                    statusChangedEvent.OrderId,
                    statusChangedEvent.Status);
                message.MarkNotified(DateTimeOffset.UtcNow);
            }
            catch (JsonException exception)
            {
                var retryAt = message.ScheduleRetry(DateTimeOffset.UtcNow, exception.Message);
                logger.LogError(
                    exception,
                    "Unable to deserialize inbox message {EventId}; retry scheduled at {RetryAt}.",
                    message.EventId,
                    retryAt);
            }
            catch (HubException exception)
            {
                var retryAt = message.ScheduleRetry(DateTimeOffset.UtcNow, exception.Message);
                logger.LogWarning(
                    exception,
                    "SignalR notification failed for event {EventId}; retry scheduled at {RetryAt}.",
                    message.EventId,
                    retryAt);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
