using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class PartConfiguration : IEntityTypeConfiguration<Part>
    {
        public void Configure(EntityTypeBuilder<Part> builder)
        {
            // Relationship: Part -> ModelParts (One-to-Many)
            // Note: This complements the ModelConfiguration relationship
            builder
                .HasMany(p => p.ModelParts)
                .WithOne(mp => mp.Part)
                .HasForeignKey(mp => mp.PartId)
                .OnDelete(DeleteBehavior.Restrict); 
                // Restrict delete: Cannot delete a Part if it is used in any Model (via ModelPart)
        }
    }
}
