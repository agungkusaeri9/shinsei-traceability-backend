using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class ProductPartRepository : GenericRepository<ProductPart>, IProductPartRepository
    {
        public ProductPartRepository(AppDbContext context) : base(context)
        {
        }
    }
}
