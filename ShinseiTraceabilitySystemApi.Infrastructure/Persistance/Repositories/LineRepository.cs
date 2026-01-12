using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class LineRepository : GenericRepository<Line>, ILineRepository
{
    public LineRepository(AppDbContext context) : base(context) { }
}

