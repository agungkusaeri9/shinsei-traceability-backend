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

            // Relationship: Line -> Orders
            builder
                .HasOne(o => o.Line)
                .WithMany() // Line does not have a collection of Orders
                .HasForeignKey(o => o.LineId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relationship: Machine -> Orders
            builder
                .HasOne(o => o.Machine)
                .WithMany() // Machine does not have a collection of Orders
                .HasForeignKey(o => o.MachineId)
                .OnDelete(DeleteBehavior.SetNull);

            // Note: Product -> Order is already configured in ProductConfiguration.cs
        }
    }
}
