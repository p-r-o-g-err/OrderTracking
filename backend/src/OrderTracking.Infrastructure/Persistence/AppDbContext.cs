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
    }
}
