using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class OrderPOConfiguration : IEntityTypeConfiguration<OrderPO>
    {
        public void Configure(EntityTypeBuilder<OrderPO> builder)
        {
            builder
                .HasIndex(po => po.PONumber)
                .IsUnique();
        }
    }
}
