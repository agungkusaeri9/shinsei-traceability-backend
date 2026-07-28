using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class PartConfiguration : IEntityTypeConfiguration<Part>
    {
        public void Configure(EntityTypeBuilder<Part> builder)
        {
            builder
                .HasMany(p => p.ProductParts)
                .WithOne(mp => mp.Part)
                .HasForeignKey(mp => mp.PartId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
