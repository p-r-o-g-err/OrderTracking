using System.Diagnostics;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderTracking.Api.Diagnostics;
using OrderTracking.Infrastructure.Persistence;

namespace OrderTracking.Api.BackgroundServices;

public sealed class OutboxPublisher(
    IServiceScopeFactory scopeFactory,
    IProducer<string, string> producer,
    ILogger<OutboxPublisher> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var foundMessages = await PublishBatchAsync(stoppingToken);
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
                    "Outbox processing failed; retrying in {RetryInterval}.",
                    RetryInterval);
                await Task.Delay(RetryInterval, stoppingToken);
            }
        }
    }

    private async Task<bool> PublishBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var dueAt = DateTimeOffset.UtcNow;
        var messages = await context.OutboxMessages
            .FromSqlInterpolated($"""
                SELECT * FROM "OutboxMessages"
                WHERE "PublishedAt" IS NULL
                  AND ("NextAttemptAt" IS NULL OR "NextAttemptAt" <= {dueAt})
                ORDER BY "CreatedAt"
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
            using var activity = OrderTrackingActivitySource.Instance.StartActivity(
                "kafka.produce",
                ActivityKind.Producer);
            activity?.SetTag("messaging.system", "kafka");
            activity?.SetTag("messaging.destination.name", message.Topic);
            activity?.SetTag("messaging.message.id", message.Id.ToString("D"));
            activity?.SetTag("order.id", message.MessageKey);

            try
            {
                await producer.ProduceAsync(
                    message.Topic,
                    new Message<string, string>
                    {
                        Key = message.MessageKey,
                        Value = message.Payload
                    },
                    cancellationToken);

                logger.LogInformation(
                    "Published order status event {EventId} for order {OrderId} to Kafka topic {Topic}.",
                    message.Id,
                    message.MessageKey,
                    message.Topic);
                message.MarkPublished(DateTimeOffset.UtcNow);
            }
            catch (KafkaException exception)
            {
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                var retryAt = message.ScheduleRetry(DateTimeOffset.UtcNow, exception.Message);
                logger.LogWarning(
                    exception,
                    "Kafka publish failed for outbox message {OutboxMessageId}; retry scheduled at {RetryAt}.",
                    message.Id,
                    retryAt);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
