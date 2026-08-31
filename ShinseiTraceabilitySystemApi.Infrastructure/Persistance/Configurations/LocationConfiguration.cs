using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class LocationConfiguration : IEntityTypeConfiguration<Location>
    {
        public void Configure(EntityTypeBuilder<Location> builder)
        {
            builder
                .Property(l => l.Position)
                .HasMaxLength(10);

            builder
                .Property(l => l.Type)
                .HasMaxLength(50);
        }
    }
}
