using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            // Relationship: Customer -> Orders
            builder
                .HasOne(o => o.Customer)
                .WithMany() // Customer does not have a collection of Orders
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relationship: PCBModel -> Orders
            builder
                .HasOne(o => o.PCBModel)
                .WithMany() // PCBModel does not have a collection of Orders
                .HasForeignKey(o => o.PCBModelId)
                .OnDelete(DeleteBehavior.SetNull);

            // Note: Product -> Order is already configured in ProductConfiguration.cs
            // Note: Line/Machine relationships are now on OrderItem

            // Relationship: OrderLot -> Orders (Many-to-One)
            builder
                .HasOne(o => o.OrderLot)
                .WithMany(l => l.Orders)
                .HasForeignKey(o => o.OrderLotId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: OrderPO -> Orders (Many-to-One)
            builder
                .HasOne(o => o.OrderPO)
                .WithMany(po => po.Orders)
                .HasForeignKey(o => o.OrderPOId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
