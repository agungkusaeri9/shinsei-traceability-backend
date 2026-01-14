using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class MachineRepository : GenericRepository<Machine>, IMachineRepository
{
    public MachineRepository(AppDbContext dbContext) : base(dbContext)
    {
    }
}
