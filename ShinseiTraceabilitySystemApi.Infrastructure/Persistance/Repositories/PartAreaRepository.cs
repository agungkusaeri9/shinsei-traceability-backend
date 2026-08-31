using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class PartAreaRepository : GenericRepository<PartArea>, IPartAreaRepository
    {
        public PartAreaRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<PartArea>> GetByPartIdAsync(int partId)
        {
            return await _context.PartAreas
                .Include(pa => pa.Area)
                .Where(pa => pa.PartId == partId)
                .ToListAsync();
        }

        public async Task DeleteByPartIdAsync(int partId)
        {
            var existing = await _context.PartAreas
                .Where(pa => pa.PartId == partId)
                .ToListAsync();

            if (existing.Any())
            {
                _context.PartAreas.RemoveRange(existing);
                await _context.SaveChangesAsync();
            }
        }

        public async Task AssignAreasAsync(int partId, IEnumerable<int> areaIds)
        {
            var existing = await _context.PartAreas
                .Where(pa => pa.PartId == partId)
                .ToListAsync();

            _context.PartAreas.RemoveRange(existing);

            var distinctAreaIds = areaIds.Distinct().ToList();
            foreach (var areaId in distinctAreaIds)
            {
                var checkArea = await _context.Areas.FindAsync(areaId);
                if (checkArea != null)
                {
                    _context.PartAreas.Add(new PartArea
                    {
                        PartId = partId,
                        AreaId = areaId,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}
