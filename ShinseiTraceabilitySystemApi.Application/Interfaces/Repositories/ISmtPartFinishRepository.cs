using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories
{
    public interface ISmtPartFinishRepository : IGenericRepository<SmtPartFinish>
    {
        Task<SmtPartFinish?> GetLastAsync ();
    }
}