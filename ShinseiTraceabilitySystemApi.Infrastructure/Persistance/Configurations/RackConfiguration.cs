using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class RackConfiguration : IEntityTypeConfiguration<Rack>
    {
        public void Configure(EntityTypeBuilder<Rack> builder)
        {
            // Relationship: Rack -> SubRacks (One-to-Many)
            builder
                .HasMany(r => r.SubRacks)
                .WithOne(sr => sr.Rack)
                .HasForeignKey(sr => sr.RackId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
