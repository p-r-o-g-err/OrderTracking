using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using OrderTracking.Api.Diagnostics;
using OrderTracking.Application.Events;
using OrderTracking.Domain.Enums;
using OrderTracking.Infrastructure.Persistence;

namespace OrderTracking.Api.BackgroundServices;

public sealed class OrderStatusEventConsumer(
    IConsumer<string, string> consumer,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<OrderStatusEventConsumer> logger) : BackgroundService
{
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(2);

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _topic = configuration["Kafka:Topics:OrderStatusChanged"]
        ?? throw new InvalidOperationException(
            "Kafka topic 'Kafka:Topics:OrderStatusChanged' is not configured.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    consumer.Subscribe(_topic);
                    break;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Unable to subscribe to Kafka topic {Topic}; retrying in {RetryInterval}.",
                        _topic,
                        RetryInterval);
                    await Task.Delay(RetryInterval, stoppingToken);
                }
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = await Task.Run(
                        () => consumer.Consume(stoppingToken),
                        stoppingToken);
                    await ProcessMessageWithRetryAsync(result, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Kafka consume failed; retrying in {RetryInterval}.",
                        RetryInterval);
                    await Task.Delay(RetryInterval, stoppingToken);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            try
            {
                consumer.Close();
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Failed to close the Kafka consumer cleanly.");
            }
        }
    }

    private async Task ProcessMessageWithRetryAsync(
        ConsumeResult<string, string> result,
        CancellationToken cancellationToken)
    {
        using var activity = OrderTrackingActivitySource.Instance.StartActivity(
            "kafka.process",
            ActivityKind.Consumer);
        activity?.SetTag("messaging.system", "kafka");
        activity?.SetTag("messaging.destination.name", result.Topic);
        activity?.SetTag("messaging.kafka.offset", result.Offset.Value);

        string payload;
        OrderStatusChangedEvent statusChangedEvent;
        try
        {
            payload = result.Message.Value;
            if (string.IsNullOrWhiteSpace(payload))
            {
                throw new InvalidDataException(
                    $"Kafka message at {result.TopicPartitionOffset} has an empty payload.");
            }

            statusChangedEvent =
                JsonSerializer.Deserialize<OrderStatusChangedEvent>(payload, SerializerOptions)
                ?? throw new InvalidDataException(
                    $"Kafka message at {result.TopicPartitionOffset} contains an empty event.");

            ValidateEvent(statusChangedEvent, result.TopicPartitionOffset);
        }
        catch (Exception exception)
            when (exception is JsonException or InvalidDataException or NotSupportedException)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            logger.LogError(
                exception,
                "Discarding invalid Kafka message at {Offset}; committing its offset to avoid blocking the partition. No dead-letter queue is configured.",
                result.TopicPartitionOffset);
            await CommitInvalidMessageWithRetryAsync(result, cancellationToken);
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var isNewMessage = await SaveToInboxAsync(
                    statusChangedEvent,
                    payload,
                    cancellationToken);

                consumer.Commit(result);
                if (isNewMessage)
                {
                    logger.LogInformation(
                        "Stored order status event {EventId} for order {OrderId} with status {Status} from Kafka offset {Offset}.",
                        statusChangedEvent.EventId,
                        statusChangedEvent.OrderId,
                        statusChangedEvent.Status,
                        result.TopicPartitionOffset);
                }
                else
                {
                    logger.LogInformation(
                        "Skipped duplicate order status event {EventId} for order {OrderId} from Kafka offset {Offset}.",
                        statusChangedEvent.EventId,
                        statusChangedEvent.OrderId,
                        result.TopicPartitionOffset);
                }

                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                logger.LogError(
                    exception,
                    "Failed to persist Kafka message at {Offset}; its offset remains uncommitted and will be retried in {RetryInterval}.",
                    result.TopicPartitionOffset,
                    RetryInterval);
                await Task.Delay(RetryInterval, cancellationToken);
            }
        }
    }

    private async Task CommitInvalidMessageWithRetryAsync(
        ConsumeResult<string, string> result,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                consumer.Commit(result);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Could not commit invalid Kafka message offset {Offset}; retrying in {RetryInterval}.",
                    result.TopicPartitionOffset,
                    RetryInterval);
                await Task.Delay(RetryInterval, cancellationToken);
            }
        }
    }

    private async Task<bool> SaveToInboxAsync(
        OrderStatusChangedEvent statusChangedEvent,
        string payload,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var alreadyReceived = await context.InboxMessages
            .AnyAsync(message => message.EventId == statusChangedEvent.EventId, cancellationToken);

        if (!alreadyReceived)
        {
            context.InboxMessages.Add(
                new InboxMessage(
                    statusChangedEvent.EventId,
                    statusChangedEvent.OrderId,
                    payload,
                    DateTimeOffset.UtcNow));
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return !alreadyReceived;
    }

    private static void ValidateEvent(
        OrderStatusChangedEvent statusChangedEvent,
        TopicPartitionOffset offset)
    {
        var isKnownStatus = Enum.TryParse<OrderStatus>(
            statusChangedEvent.Status,
            ignoreCase: false,
            out var status);

        if (statusChangedEvent.Type != "order.status.changed.v1"
            || statusChangedEvent.EventId == Guid.Empty
            || statusChangedEvent.OrderId == Guid.Empty
            || string.IsNullOrWhiteSpace(statusChangedEvent.OrderNumber)
            || !isKnownStatus
            || status.ToString() != statusChangedEvent.Status
            || statusChangedEvent.ChangedAt == default)
        {
            throw new InvalidDataException(
                $"Kafka message at {offset} does not match the order status event contract.");
        }
    }
}
