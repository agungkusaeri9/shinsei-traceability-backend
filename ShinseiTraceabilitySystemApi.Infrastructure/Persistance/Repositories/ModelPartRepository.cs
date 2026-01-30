using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class ModelPartRepository : GenericRepository<ModelPart>, IModelPartRepository
    {
        public ModelPartRepository(AppDbContext context) : base(context)
        {
        }
    }
}
