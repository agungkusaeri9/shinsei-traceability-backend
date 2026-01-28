using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class PartBatchRepository : GenericRepository<PartBatch>, IPartBatchRepository
{
    public PartBatchRepository(AppDbContext context) : base(context)
    {
    }
}
