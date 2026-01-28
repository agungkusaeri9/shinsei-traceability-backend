using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class PartAcceptanceRepository : GenericRepository<PartAcceptance>, IPartAcceptanceRepository
{
    public PartAcceptanceRepository(AppDbContext context) : base(context)
    {
    }
}
