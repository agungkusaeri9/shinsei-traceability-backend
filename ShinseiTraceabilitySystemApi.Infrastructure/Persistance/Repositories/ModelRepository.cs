using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class ModelRepository : GenericRepository<Model>, IModelRepository
{
    public ModelRepository(AppDbContext dbContext) : base(dbContext)
    {
    }
}
