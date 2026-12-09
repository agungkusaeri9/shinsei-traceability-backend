using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class OrderRepository : GenericRepository<Order>, IOrderRepository
{
    public OrderRepository(AppDbContext context) : base(context) { }

    public async Task<List<Order>> GetByIdsWithLockAsync(List<int> ids)
    {
        if (ids.Count == 0) return [];

        var parameters = new List<MySqlParameter>();
        foreach (var id in ids.Distinct().OrderBy(id => id))
            parameters.Add(new MySqlParameter($"@id{parameters.Count}", id));

        var parameterNames = string.Join(",", parameters.Select(parameter => parameter.ParameterName));
        var sql = $"SELECT * FROM orders WHERE Id IN ({parameterNames}) ORDER BY Id FOR UPDATE";
        return await _context.Orders.FromSqlRaw(sql, parameters.ToArray()).ToListAsync();
    }
}
