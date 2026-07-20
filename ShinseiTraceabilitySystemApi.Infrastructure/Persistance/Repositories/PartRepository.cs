using Microsoft.EntityFrameworkCore;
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
    }
}
