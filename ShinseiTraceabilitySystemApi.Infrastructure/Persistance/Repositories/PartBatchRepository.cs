using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class PartBatchRepository : GenericRepository<PartBatch>, IPartBatchRepository
{
    public PartBatchRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<List<PartBatch>> GetByIdsWithLockAsync(List<int> ids)
    {
        if (ids == null || !ids.Any()) return new List<PartBatch>();
        
        // Use raw SQL to lock rows (FOR UPDATE)
        // Ensure IDs are safe (int)
        var idsString = string.Join(",", ids);
        
        return await _context.PartBatches
            .FromSqlRaw($"SELECT * FROM part_batches WHERE Id IN ({idsString}) FOR UPDATE")
            .ToListAsync();
    }
}
