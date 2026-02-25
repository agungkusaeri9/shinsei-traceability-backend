using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class ModelConfiguration : IEntityTypeConfiguration<Model>
    {
        public void Configure(EntityTypeBuilder<Model> builder)
        {
            // Relationship: Model -> Customer (Many-to-One)
            builder
                .HasOne(m => m.Customer)
                .WithMany() // Assuming Customer does not need a Models collection navigation property for now
                .HasForeignKey(m => m.CustomerId)
                .OnDelete(DeleteBehavior.SetNull); // Or Restrict, depending on requirement. SetNull allows keeping models if customer is deleted.

            // Relationship: Model -> ModelParts (One-to-Many)
            builder
                .HasMany(m => m.ModelParts)
                .WithOne(mp => mp.Model)
                .HasForeignKey(mp => mp.ModelId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship: Model -> Orders (One-to-Many)
            // Note: Model does not have a navigation property for Orders, but Order has ModelId
            builder
                .HasMany<Order>()
                .WithOne(o => o.Model)
                .HasForeignKey(o => o.ModelId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
