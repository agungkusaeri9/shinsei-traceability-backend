using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class PartHistoryConfiguration : IEntityTypeConfiguration<PartHistory>
    {
        public void Configure(EntityTypeBuilder<PartHistory> builder)
        {
            /**
             * NOTE: (Optinonal) add ICollection to part batch entity and area entity for relationship
             */

            builder
                .HasOne(ph => ph.PartBatch)
                .WithMany(pb => pb.PartHistories)
                .HasForeignKey(ph => ph.PartBatchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .HasOne(ph => ph.Area)
                .WithMany()
                .HasForeignKey(ph => ph.AreaId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
