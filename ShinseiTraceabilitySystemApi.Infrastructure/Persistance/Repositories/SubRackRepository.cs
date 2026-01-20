using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class SubRackRepository : GenericRepository<SubRack>, ISubRackRepository
{
    public SubRackRepository(AppDbContext context) : base(context)
    {
    }
}
