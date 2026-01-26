using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class ModelPartConfiguration : IEntityTypeConfiguration<ModelPart>
    {
        public void Configure(EntityTypeBuilder<ModelPart> builder)
        {
            // Composite Key (if not already defined by convention, good to be explicit)
            // Assuming Id is the PK based on previous context (BaseEntity<int>), 
            // but if it's a pure join table it might use composite key.
            // Let's check ModelPart entity definition again to be sure.
            // Based on previous memory: "Created ModelPart entity (Id, ModelId, PartId, Quantity)"
            // So it has an Id.
            
            // Relationship: ModelPart -> Model
            builder
                .HasOne(mp => mp.Model)
                .WithMany(m => m.ModelParts)
                .HasForeignKey(mp => mp.ModelId)
                .OnDelete(DeleteBehavior.Cascade); 
                // Cascade: If Model is deleted, the link (ModelPart) is deleted.

            // Relationship: ModelPart -> Part
            builder
                .HasOne(mp => mp.Part)
                .WithMany() // Part usually doesn't have a collection of ModelParts (unless added)
                .HasForeignKey(mp => mp.PartId)
                .OnDelete(DeleteBehavior.Restrict);
                // Restrict: Cannot delete a Part if it is used in a Model.
        }
    }
}
