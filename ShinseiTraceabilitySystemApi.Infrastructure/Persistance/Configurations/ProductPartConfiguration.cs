using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class ProductPartConfiguration : IEntityTypeConfiguration<ProductPart>
    {
        public void Configure(EntityTypeBuilder<ProductPart> builder)
        {
            builder.HasIndex(pp => new { pp.ProductId, pp.PartId, pp.JetNumber, pp.LineId, pp.MachineId })
                .IsUnique();

            // Relationship: ProductPart -> Product
            builder
                .HasOne(pp => pp.Product)
                .WithMany(p => p.ProductParts)
                .HasForeignKey(pp => pp.ProductId)
                .OnDelete(DeleteBehavior.Cascade); 
                // Cascade: If Product is deleted, the link (ProductPart) is deleted.

            // Relationship: ProductPart -> Part
            builder
                .HasOne(pp => pp.Part)
                .WithMany(p => p.ProductParts)
                .HasForeignKey(pp => pp.PartId)
                .OnDelete(DeleteBehavior.Restrict);
                // Restrict: Cannot delete a Part if it is used in a Product.

            // Relationship: ProductPart -> Line (Many-to-One)
            builder
                .HasOne(pp => pp.Line)
                .WithMany()
                .HasForeignKey(pp => pp.LineId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: ProductPart -> Machine (Many-to-One)
            builder
                .HasOne(pp => pp.Machine)
                .WithMany()
                .HasForeignKey(pp => pp.MachineId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
