using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class PartLocationConfiguration : IEntityTypeConfiguration<PartLocation>
    {
        public void Configure(EntityTypeBuilder<PartLocation> builder)
        {
            builder
                .HasIndex(pl => new { pl.PartId, pl.LocationId, pl.Position })
                .IsUnique();

            builder
                .Property(pl => pl.Position)
                .HasDefaultValue("")
                .IsRequired()
                .HasMaxLength(10);

            builder
                .HasOne(pl => pl.Part)
                .WithMany(p => p.PartLocations)
                .HasForeignKey(pl => pl.PartId)
                .OnDelete(DeleteBehavior.Cascade);

            builder
                .HasOne(pl => pl.Location)
                .WithMany(l => l.PartLocations)
                .HasForeignKey(pl => pl.LocationId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
