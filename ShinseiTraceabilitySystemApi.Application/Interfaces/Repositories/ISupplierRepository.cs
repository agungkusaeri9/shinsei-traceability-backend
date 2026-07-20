using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

public interface ISupplierRepository : IGenericRepository<Supplier>
{
    Task<Supplier?> GetLastAsync();
}

