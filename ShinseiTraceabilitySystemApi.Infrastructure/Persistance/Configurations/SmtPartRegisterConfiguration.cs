using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Configurations
{
    public class SmtPartRegisterConfiguration : IEntityTypeConfiguration<SmtPartRegister>
    {
        public void Configure(EntityTypeBuilder<SmtPartRegister> builder)
        {
            //builder
            //    .HasOne(spr => spr.PartBatch)
            //    .WithMany()
            //    .HasForeignKey(spr => spr.StkNumber)
            //    .OnDelete(DeleteBehavior.Cascade);

            //builder
            //    .HasOne(spr => spr.Customer)
            //    .WithMany()
            //    .HasForeignKey(spr => spr.CustomerId)
            //    .OnDelete(DeleteBehavior.Cascade);

            //builder
            //    .HasOne(spr => spr.Line)
            //    .WithMany()
            //    .HasForeignKey(spr => spr.LineId)
            //    .OnDelete(DeleteBehavior.Cascade);

            //builder
            //    .HasOne(spr => spr.Machine)
            //    .WithMany()
            //    .HasForeignKey(spr => spr.MachineId)
            //    .OnDelete(DeleteBehavior.Cascade);

            //builder
            //    .HasOne(spr => spr.Machine)
            //    .WithMany()
            //    .HasForeignKey(spr => spr.MachineId)
            //    .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
