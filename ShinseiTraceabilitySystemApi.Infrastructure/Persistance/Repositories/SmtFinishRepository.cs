using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class SmtFinishRepository : GenericRepository<SmtPartFinish>, ISmtPartFinishRepository
    {
        public SmtFinishRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<SmtPartFinish?> GetLastAsync()
        {        
            var result = await _context.SmtPartFinishes
                .OrderByDescending(spf => spf.Id)
                .FirstOrDefaultAsync();

            return result;
        }
    }
}