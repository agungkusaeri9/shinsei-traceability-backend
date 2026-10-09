using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations;

public class OrderPartStkConfiguration : IEntityTypeConfiguration<OrderPartStk>
{
    public void Configure(EntityTypeBuilder<OrderPartStk> builder)
    {
        builder.HasIndex(x => new { x.OrderPartId, x.PartBatchId }).IsUnique();

        builder.HasOne(x => x.OrderPart)
            .WithMany(x => x.OrderPartStks)
            .HasForeignKey(x => x.OrderPartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PartBatch)
            .WithMany(x => x.OrderPartStks)
            .HasForeignKey(x => x.PartBatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
