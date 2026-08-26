using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class PrinterConfigRepository : GenericRepository<PrinterConfig>, IPrinterConfigRepository
{
    public PrinterConfigRepository(AppDbContext context) : base(context) { }
}
