using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class RackRepository : GenericRepository<Rack>, IRackRepository
{
    public RackRepository(AppDbContext context) : base(context) { }
}
