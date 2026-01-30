using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

public interface IPartBatchRepository : IGenericRepository<PartBatch>
{
    Task<List<PartBatch>> GetByIdsWithLockAsync(List<int> ids);
}
