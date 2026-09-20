using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class OrderLotConfiguration : IEntityTypeConfiguration<OrderLot>
    {
        public void Configure(EntityTypeBuilder<OrderLot> builder)
        {
            builder
                .HasIndex(l => l.LotNumber)
                .IsUnique();
        }
    }
}
