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
               .HasOne(s => s.Order)
               .WithMany()
               .HasForeignKey(s => s.OrderId)
               .OnDelete(DeleteBehavior.Cascade);

            builder
               .HasOne(s => s.PartBatch)
               .WithMany()
               .HasForeignKey(s => s.PartBatchId)
               .OnDelete(DeleteBehavior.Cascade);

            builder
               .HasOne(s => s.User)
               .WithMany()
               .HasForeignKey(s => s.UserId)
               .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
