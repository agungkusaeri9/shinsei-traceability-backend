using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class ProductPartConfiguration : IEntityTypeConfiguration<ProductPart>
    {
        public void Configure(EntityTypeBuilder<ProductPart> builder)
        {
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
                .OnDelete(DeleteBehavior.SetNull);

            // Relationship: ProductPart -> Machine (Many-to-One)
            builder
                .HasOne(pp => pp.Machine)
                .WithMany()
                .HasForeignKey(pp => pp.MachineId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
