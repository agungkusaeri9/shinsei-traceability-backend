using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options): base(options)
        {

        }

        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Rack> Racks { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Line> Lines { get; set; }
        public DbSet<Machine> Machines { get; set; }
        public DbSet<Part> Parts { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Maker> Makers { get; set; }
        public DbSet<SubRack> SubRacks { get; set; }
        public DbSet<Area> Areas { get; set; }
        public DbSet<ProductPart> ProductParts { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<OrderParts> OrderParts { get; set; }
        public DbSet<OrderPartStk> OrderPartStks { get; set; }
        public DbSet<PCBModel> PCBModels { get; set; }
        public DbSet<PartBatch> PartBatches { get; set; }
        public DbSet<PartAcceptance> PartAcceptances { get; set; }
        public DbSet<Location> Locations { get; set; }
        public DbSet<MaterialFeeding> MaterialFeedings { get; set; }
        public DbSet<MaterialFeedingItem> MaterialFeedingItems { get; set; }
        public DbSet<WhStockIn> WhStockIns { get; set; }

        public DbSet<STKNumberSequence> STKNumberSequences { get; set; }

        public DbSet<PartLocation> PartLocations { get; set; }
        public DbSet<PartArea> PartAreas { get; set; }


        // SMT Area
        public DbSet<PartHistory> PartHistories { get; set; }
        public DbSet<SmtPartRegister> SmtPartRegisters { get; set; }
        public DbSet<SmtPartFinish> SmtPartFinishes { get; set; }
        public DbSet<OrderAndSmtLot> OrderAndSmtLots { get; set; }
        public DbSet<OrderLot> OrderLots { get; set; }
        public DbSet<OrderPO> OrderPOs { get; set; }
        public DbSet<AssyRegister> AssyRegisters { get; set; }
        public DbSet<AssyFinish> AssyFinishes {get; set;}
        public DbSet<Assy> Assys { get; set; }
        public DbSet<AssyBox> AssyBoxes { get; set; }
        public DbSet<Smt> Smts {get; set;}
        public DbSet<PrinterConfig> PrinterConfigs { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
