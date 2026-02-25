using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class PartConfiguration : IEntityTypeConfiguration<Part>
    {
        public void Configure(EntityTypeBuilder<Part> builder)
        {
            // Relationship: Part -> ProductParts (One-to-Many)
            // Note: This complements the ProductConfiguration relationship
            builder
                .HasMany(p => p.ProductParts)
                .WithOne(mp => mp.Part)
                .HasForeignKey(mp => mp.PartId)
                .OnDelete(DeleteBehavior.Restrict); 
                // Restrict delete: Cannot delete a Part if it is used in any Product (via ProductPart)

            // Relationship: Part -> Location (One-to-One)
            builder
                .HasOne(p => p.Location)
                .WithOne(l => l.Part)
                .HasForeignKey<Part>(p => p.LocationId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
