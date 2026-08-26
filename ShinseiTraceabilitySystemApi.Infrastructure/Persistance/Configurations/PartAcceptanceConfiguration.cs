using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class PartAcceptanceConfiguration : IEntityTypeConfiguration<PartAcceptance>
    {
        public void Configure(EntityTypeBuilder<PartAcceptance> builder)
        {
            // Relationship: PartAcceptance (1) -> PartBatch (1)
            builder.HasOne(pa => pa.PartBatch)
                .WithOne(pb => pb.PartAcceptance)
                .HasForeignKey<PartAcceptance>(pa => pa.PartBatchId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship: PartAcceptance (*) -> Worker (1)
            builder.HasOne(pa => pa.Worker)
                .WithMany() // User (Worker) might not have a collection of Acceptances explicitly defined
                .HasForeignKey(pa => pa.WorkerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: PartAcceptance (*) -> Area (1, optional)
            builder.HasOne(pa => pa.Area)
                .WithMany()
                .HasForeignKey(pa => pa.AreaId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            // Relationship: PartAcceptance (*) -> Location (1, optional)
            builder.HasOne(pa => pa.Location)
                .WithMany()
                .HasForeignKey(pa => pa.LocationId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
