using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations;

public class OrderPoLotConfiguration : IEntityTypeConfiguration<OrderPoLot>
{
    public void Configure(EntityTypeBuilder<OrderPoLot> builder)
    {
        builder
            .HasIndex(x => new { x.OrderPOId, x.OrderLotId })
            .IsUnique();

        builder
            .HasOne(x => x.OrderPO)
            .WithMany(x => x.OrderPoLots)
            .HasForeignKey(x => x.OrderPOId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.OrderLot)
            .WithMany(x => x.OrderPoLots)
            .HasForeignKey(x => x.OrderLotId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
