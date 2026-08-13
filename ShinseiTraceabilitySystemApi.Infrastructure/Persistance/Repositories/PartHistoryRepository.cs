using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class PartHistoryRepository : GenericRepository<PartHistory>, IPartHistoryRepository
    {
        public PartHistoryRepository(AppDbContext context) : base(context)
        {
        }
        
        public async Task<PartHistory?> GetLatestAsync(string stkNumber)
        {
            return await _context.PartHistories
                .Include(x => x.Area)
                .Where(x => x.PartBatch != null && x.PartBatch.StkNumber == stkNumber)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();
        }
        
        
    }
}
