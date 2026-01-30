using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class STKNumberSequenceConfiguration : IEntityTypeConfiguration<STKNumberSequence>
    {
        public void Configure(EntityTypeBuilder<STKNumberSequence> builder)
        {
            builder.HasIndex(x => x.SequenceDate)
                .IsUnique();
        }
    }
}