using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class OrderRepository : GenericRepository<Order>, IOrderRepository
{
    public OrderRepository(AppDbContext context) : base(context) { }
}
