using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories 
{
    public class SmtPartRegisterRepository : GenericRepository<SmtPartRegister>, ISmtPartRegisterRepository
    {
        public SmtPartRegisterRepository(AppDbContext context) : base(context)
        {
        }
    }
}