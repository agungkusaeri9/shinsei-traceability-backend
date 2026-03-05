using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class SmtPartFinishConfiguration : IEntityTypeConfiguration<SmtPartFinish>
    {
        public void Configure(EntityTypeBuilder<SmtPartFinish> builder)
        {
            builder
                .HasIndex(spf => new { spf.LotDate, spf.RunningNumber })
                .IsUnique();
        }
    }
}