using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class AreaRepository : GenericRepository<Area>, IAreaRepository
{
    public AreaRepository(AppDbContext context) : base(context) { }

    public async Task<Area?> GetWarehouse1Async()
    {
        return await _context.Areas
            .FirstOrDefaultAsync(a => a.Name.ToLower() == "warehouse 1" ||
                                      a.Name.ToLower() == "warehouse1" ||
                                      a.Name.ToLower() == "wh1" ||
                                      a.Name.ToLower() == "wh 1" ||
                                      a.Name.ToLower() == "plant 1" ||
                                      a.Name.ToLower() == "p1" ||
                                      a.Id == 1);
    }

    public async Task<Area?> GetWarehouse2Async()
    {
        return await _context.Areas
            .FirstOrDefaultAsync(a => a.Name.ToLower() == "warehouse 2" ||
                                      a.Name.ToLower() == "warehouse2" ||
                                      a.Name.ToLower() == "wh2" ||
                                      a.Name.ToLower() == "wh 2" ||
                                      a.Name.ToLower() == "plant 2" ||
                                      a.Name.ToLower() == "p2" ||
                                      a.Id == 2);
    }
}
