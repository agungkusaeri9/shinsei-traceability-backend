using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

public interface ISTKNumberSequenceRepository : IGenericRepository<STKNumberSequence>
{
    Task<STKNumberSequence> GetOrInitSequenceAsync(DateOnly date);
}
