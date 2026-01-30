using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            // Relationship: OrderItem -> Part (One-to-Many inverted)
            // One Part can be in many OrderItems
            builder
                .HasOne(oi => oi.PartBatch)
                .WithMany() // Part does not have a navigation collection for OrderItems
                .HasForeignKey(oi => oi.PartBatchId)
                .OnDelete(DeleteBehavior.Restrict); 
                // Restrict: Cannot delete a Part if it is referenced in an OrderItem

            // Relationship: OrderItem -> Order (Many-to-One)
            builder
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
                // Cascade: If Order is deleted, its Items are also deleted
        }
    }
}
