using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class AssyRegisterRepository : GenericRepository<AssyRegister>, IAssyRegisterRepository
    {
        public AssyRegisterRepository(AppDbContext context) : base(context)
        {
        }
    }
}