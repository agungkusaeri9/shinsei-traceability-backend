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

            builder
                .HasOne(o => o.OrderLotProduct)
                .WithMany()
                .HasForeignKey(o => o.OrderLotProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .HasOne(o => o.OrderPoLot)
                .WithMany(reference => reference.Orders)
                .HasForeignKey(o => o.OrderPoLotId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
