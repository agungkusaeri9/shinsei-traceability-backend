using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class SmtConfiguration : IEntityTypeConfiguration<Smt>
    {
        public void Configure(EntityTypeBuilder<Smt> builder)
        {
            builder
               .HasOne(s => s.Lot)
               .WithMany()
               .HasForeignKey(s => s.LotId)
               .OnDelete(DeleteBehavior.Restrict);

            builder
               .HasOne(s => s.PartBatch)
               .WithMany()
               .HasForeignKey(s => s.PartBatchId)
               .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(s => s.ProductPart)
                .WithMany(part => part.Smts)
                .HasForeignKey(s => s.ProductPartId)
                .OnDelete(DeleteBehavior.Restrict);

            builder
               .HasOne(s => s.User)
               .WithMany()
               .HasForeignKey(s => s.UserId)
               .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
