using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class OrderPartsConfiguration : IEntityTypeConfiguration<OrderParts>
    {
        public void Configure(EntityTypeBuilder<OrderParts> builder)
        {
            // Relationship: OrderParts -> Order (Many-to-One)
            builder
                .HasOne(op => op.Order)
                .WithMany(o => o.OrderParts)
                .HasForeignKey(op => op.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship: OrderParts -> Part (Many-to-One)
            builder
                .HasOne(op => op.Part)
                .WithMany()
                .HasForeignKey(op => op.PartId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
