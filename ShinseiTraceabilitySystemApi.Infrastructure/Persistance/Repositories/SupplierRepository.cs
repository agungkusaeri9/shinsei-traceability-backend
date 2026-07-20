using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class SupplierRepository : GenericRepository<Supplier>, ISupplierRepository
{
    public SupplierRepository(AppDbContext context) : base(context) { }
    public async Task<Supplier?> GetLastAsync()
    {
        return await _context.Suppliers
            .OrderByDescending(x => x.Code)
            .FirstOrDefaultAsync();
    }
}

