using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class MaterialFeedingRepository : GenericRepository<MaterialFeeding>, IMaterialFeedingRepository
{
    public MaterialFeedingRepository(AppDbContext context) : base(context)
    {
    }
}
