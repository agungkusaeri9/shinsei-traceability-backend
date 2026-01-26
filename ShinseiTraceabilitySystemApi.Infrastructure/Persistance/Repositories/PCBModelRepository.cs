using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class PCBModelRepository : GenericRepository<PCBModel>, IPCBModelRepository
    {
        public PCBModelRepository(AppDbContext context) : base(context)
        {
        }
    }
}