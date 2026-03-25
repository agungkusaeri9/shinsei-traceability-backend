using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class AssyFinishRepository : GenericRepository<AssyFinish>, IAssyFinishRepository
    {
        public AssyFinishRepository(AppDbContext context) : base(context)
        {
        }
    }
}