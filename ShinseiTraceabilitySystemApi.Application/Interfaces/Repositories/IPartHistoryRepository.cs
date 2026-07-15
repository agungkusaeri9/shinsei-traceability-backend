using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories
{
    public interface IPartHistoryRepository : IGenericRepository<PartHistory>
    {
        Task<PartHistory?> GetLatestAsync(string stkNumber);
    }
}
