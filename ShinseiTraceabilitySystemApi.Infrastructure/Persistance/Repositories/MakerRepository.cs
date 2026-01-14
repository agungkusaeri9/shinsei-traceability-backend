using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class MakerRepository : GenericRepository<Maker>, IMakerRepository
{
    public MakerRepository(AppDbContext dbContext) : base(dbContext)
    {
    }
}
