using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class PartBatchRepository : GenericRepository<PartBatch>, IPartBatchRepository
{
    public PartBatchRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<List<PartBatch>> GetByIdsWithLockAsync(List<int> ids)
    {
        if (ids == null || !ids.Any()) return new List<PartBatch>();
        
        var parameters = new List<MySqlParameter>();
        var parameterNames = new List<string>();

        for (var i = 0; i < ids.Count; i++)
        {
            var paramName = $"@id{i}";
            parameterNames.Add(paramName);
            parameters.Add(new MySqlParameter(paramName, ids[i]));
        }

        var inClause = string.Join(",", parameterNames);
        var sql = "SELECT * FROM part_batches WHERE Id IN (" + inClause + ") FOR UPDATE";

        return await _context.PartBatches
            .FromSqlRaw(sql, parameters.ToArray())
            .ToListAsync();
    }
}
