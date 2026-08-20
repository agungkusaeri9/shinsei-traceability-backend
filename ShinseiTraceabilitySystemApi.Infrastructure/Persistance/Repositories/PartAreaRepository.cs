using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class PartAreaRepository : GenericRepository<PartArea>, IPartAreaRepository
    {
        public PartAreaRepository(AppDbContext context) : base(context)
        {
        }
    }
}
