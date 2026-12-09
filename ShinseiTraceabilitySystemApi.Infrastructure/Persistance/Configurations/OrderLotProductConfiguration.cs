using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations;

public class OrderLotProductConfiguration : IEntityTypeConfiguration<OrderLotProduct>
{
    public void Configure(EntityTypeBuilder<OrderLotProduct> builder)
    {
        builder.HasIndex(reference => new { reference.OrderLotId, reference.ProductId }).IsUnique();

        builder.HasOne(reference => reference.OrderLot)
            .WithMany(lot => lot.OrderLotProducts)
            .HasForeignKey(reference => reference.OrderLotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(reference => reference.Product)
            .WithMany()
            .HasForeignKey(reference => reference.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
