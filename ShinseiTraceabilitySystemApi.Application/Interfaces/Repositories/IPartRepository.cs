using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories
{
    public interface IPartRepository : IGenericRepository<Part>
    {
        Task AddRangeAsync(IEnumerable<Part> parts);
        Task<List<LatestPartHistorySummary>> GetLatestPartHistorySummariesAsync();
    }
}
