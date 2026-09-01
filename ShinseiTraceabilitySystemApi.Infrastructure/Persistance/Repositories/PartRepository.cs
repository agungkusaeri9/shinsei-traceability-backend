using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class PartRepository : GenericRepository<Part>, IPartRepository
    {
        public PartRepository(AppDbContext context) : base(context)
        {
        }

        public async Task AddRangeAsync(IEnumerable<Part> parts)
        {
            await _dbSet.AddRangeAsync(parts);
            await _context.SaveChangesAsync();
        }

        public async Task<List<LatestPartHistorySummary>> GetLatestPartHistorySummariesAsync()
        {
            var latestHistoryIdsQuery = _context.PartHistories
                .GroupBy(ph => ph.PartBatchId)
                .Select(g => g.Max(ph => ph.Id));

            return await _context.PartHistories
                .Where(ph => latestHistoryIdsQuery.Contains(ph.Id))
                .Select(ph => new LatestPartHistorySummary
                {
                    PartBatchId = ph.PartBatchId,
                    AreaId = ph.AreaId,
                    AreaName = ph.Area != null ? ph.Area.Name : null,
                    Action = ph.Action
                })
                .ToListAsync();
        }
    }
}
