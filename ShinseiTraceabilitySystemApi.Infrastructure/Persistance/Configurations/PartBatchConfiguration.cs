using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class PartBatchConfiguration : IEntityTypeConfiguration<PartBatch>
    {
        public void Configure(EntityTypeBuilder<PartBatch> builder)
        {
            // Relationship: Part (1) -> PartBatch (*)
            builder.HasOne(pb => pb.Part)
                .WithMany(p => p.PartBatches)
                .HasForeignKey(pb => pb.PartId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: PartBatch (1) -> PartAcceptance (0..1)
            builder.HasOne(pb => pb.PartAcceptance)
                .WithOne(pa => pa.PartBatch)
                .HasForeignKey<PartAcceptance>(pa => pa.PartBatchId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Property(x => x.MoistureProof)
                .HasDefaultValue(false);

            builder.HasIndex(x => x.StkNumber)
                .IsUnique();
        }
    }
}
