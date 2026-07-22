using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class SmtRepository : GenericRepository<Smt>, ISmtRepository
    {
        public SmtRepository(AppDbContext context) : base(context)
        {
        }
    }
}
