using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            // Relationship: Product -> Customer (Many-to-One)
            builder
                .HasOne(p => p.Customer)
                .WithMany() // Assuming Customer does not need a Products collection navigation property for now
                .HasForeignKey(p => p.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relationship: Product -> ProductParts (One-to-Many)
            builder
                .HasMany(p => p.ProductParts)
                .WithOne(pp => pp.Product)
                .HasForeignKey(pp => pp.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship: Product -> Orders (One-to-Many)
            // Note: Product does not have a navigation property for Orders, but Order has ProductId
            builder
                .HasMany<Order>()
                .WithOne(o => o.Product)
                .HasForeignKey(o => o.ProductId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
