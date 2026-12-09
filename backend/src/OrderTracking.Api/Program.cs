using System.Text.Json.Serialization;
using Confluent.Kafka;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OrderTracking.Api.BackgroundServices;
using OrderTracking.Api.Diagnostics;
using OrderTracking.Api.Hubs;
using OrderTracking.Api.Middleware;
using OrderTracking.Api.SeedData;
using OrderTracking.Application.Interfaces;
using OrderTracking.Application.Services;
using OrderTracking.Infrastructure.Messaging;
using OrderTracking.Infrastructure.Persistence;
using OrderTracking.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
var kafkaBootstrapServers = builder.Configuration["Kafka:BootstrapServers"]
    ?? throw new InvalidOperationException("Kafka bootstrap servers are not configured.");
var kafkaConsumerGroupId = builder.Configuration["Kafka:ConsumerGroupId"]
    ?? throw new InvalidOperationException("Kafka consumer group ID is not configured.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("OrderTracking.Api"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddNpgsql()
            .AddSource(OrderTrackingActivitySource.Name);

        if (!string.IsNullOrWhiteSpace(
                builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            tracing.AddOtlpExporter();
        }
    });
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderStatusEventOutbox, OrderStatusEventOutbox>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSingleton<IProducer<string, string>>(_ =>
    new ProducerBuilder<string, string>(new ProducerConfig
    {
        BootstrapServers = kafkaBootstrapServers,
        EnableIdempotence = true,
        Acks = Acks.All,
        MessageTimeoutMs = 10000
    }).Build());
builder.Services.AddSingleton<IConsumer<string, string>>(_ =>
    new ConsumerBuilder<string, string>(new ConsumerConfig
    {
        BootstrapServers = kafkaBootstrapServers,
        GroupId = kafkaConsumerGroupId,
        AutoOffsetReset = AutoOffsetReset.Earliest,
        EnableAutoCommit = false
    }).Build());
builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddHostedService<OrderStatusEventConsumer>();
builder.Services.AddHostedService<InboxSignalRPublisher>();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields =
        HttpLoggingFields.RequestMethod
        | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode;
});
builder.Services.AddSignalR();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{typeof(Program).Assembly.GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    if (await DevelopmentDataSeeder.SeedAsync(dbContext))
    {
        app.Logger.LogInformation("Seeded development database with demo orders.");
    }
}

app.UseHttpLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseAuthorization();

app.MapControllers();
app.MapHub<OrderStatusHub>("/hubs/order-status");

app.Run();

public partial class Program
{
}
