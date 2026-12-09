using Microsoft.EntityFrameworkCore;
using OrderTracking.Domain.Entities;

namespace OrderTracking.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>("order_number_sequence", schema: "public")
            .StartsAt(1)
            .IncrementsBy(1);

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(order => order.Id);
            entity.Property(order => order.OrderNumber)
                .HasMaxLength(50)
                .IsRequired();
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.Property(order => order.Description)
                .HasMaxLength(1000)
                .IsRequired();
            entity.Property(order => order.Status).HasConversion<string>().IsRequired();
            entity.Property(order => order.CreatedAt).IsRequired();
            entity.Property(order => order.UpdatedAt).IsRequired();
            entity.Property<uint>("xmin").IsRowVersion();
            entity.HasMany(order => order.StatusHistory)
                .WithOne()
                .HasForeignKey(history => history.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(order => order.StatusHistory)
                .HasField("_statusHistory")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<OrderStatusHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.Property(history => history.Status).HasConversion<string>().IsRequired();
            entity.Property(history => history.ChangedAt).IsRequired();
            entity.HasIndex(history => new { history.OrderId, history.ChangedAt });
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Topic).HasMaxLength(200).IsRequired();
            entity.Property(message => message.MessageKey).HasMaxLength(200).IsRequired();
            entity.Property(message => message.Payload).IsRequired();
            entity.Property(message => message.CreatedAt).IsRequired();
            entity.Property(message => message.LastError).HasMaxLength(2000);
            entity.HasIndex(message => new
            {
                message.PublishedAt,
                message.NextAttemptAt,
                message.CreatedAt
            });
        });

        modelBuilder.Entity<InboxMessage>(entity =>
        {
            entity.HasKey(message => message.EventId);
            entity.Property(message => message.Payload).IsRequired();
            entity.Property(message => message.ReceivedAt).IsRequired();
            entity.Property(message => message.LastError).HasMaxLength(2000);
            entity.HasIndex(message => new
            {
                message.NotifiedAt,
                message.NextAttemptAt,
                message.ReceivedAt
            });
        });
    }
}
