using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class PartHistoryRepository : GenericRepository<PartHistory>, IPartHistoryRepository
    {
        public PartHistoryRepository(AppDbContext context) : base(context)
        {
        }
    }
}
