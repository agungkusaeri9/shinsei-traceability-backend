using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class WhStockInConfiguration : IEntityTypeConfiguration<WhStockIn>
    {
        public void Configure(EntityTypeBuilder<WhStockIn> builder)
        {
            builder.HasOne(si => si.PartBatch)
                .WithMany(pb => pb.WhStockIns)
                .HasForeignKey(si => si.PartBatchId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(si => si.Location)
                .WithMany()
                .HasForeignKey(si => si.LocationId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
