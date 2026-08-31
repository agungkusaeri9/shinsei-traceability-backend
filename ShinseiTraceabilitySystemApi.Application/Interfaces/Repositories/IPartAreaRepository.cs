using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories
{
    public interface IPartAreaRepository : IGenericRepository<PartArea>
    {
        Task<List<PartArea>> GetByPartIdAsync(int partId);
        Task AssignAreasAsync(int partId, IEnumerable<int> areaIds);
        Task DeleteByPartIdAsync(int partId);
    }
}
