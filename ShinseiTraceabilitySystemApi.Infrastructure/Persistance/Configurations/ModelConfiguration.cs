using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class ModelConfiguration : IEntityTypeConfiguration<Model>
    {
        public void Configure(EntityTypeBuilder<Model> builder)
        {
            builder
                .HasMany(m => m.Parts)
                .WithMany(p => p.Models)
                .UsingEntity<Dictionary<string, object>>(
                    "model_parts",
                    j => j.HasOne<Part>().WithMany().HasForeignKey("PartId"),
                    j => j.HasOne<Model>().WithMany().HasForeignKey("ModelId")
                );
        }
    }
}
