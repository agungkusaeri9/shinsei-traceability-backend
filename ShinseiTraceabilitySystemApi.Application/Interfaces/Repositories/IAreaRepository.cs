using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

public interface IAreaRepository : IGenericRepository<Area>
{
    Task<Area?> GetWarehouse1Async();
    Task<Area?> GetWarehouse2Async();
}
