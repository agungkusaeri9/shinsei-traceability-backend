using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;

public class STKNumberSequenceRepository : GenericRepository<STKNumberSequence>, ISTKNumberSequenceRepository
{
    private readonly new AppDbContext _context;

    public STKNumberSequenceRepository(AppDbContext context) : base(context)
    {   
        _context = context;
    }

    public async Task<STKNumberSequence> GetOrInitSequenceAsync(DateOnly date)
    {
        var seq = await _context.STKNumberSequences
                .FromSqlRaw("""
                    SELECT * FROM stk_number_sequences
                    WHERE SequenceDate = @date
                    FOR UPDATE
                """, new MySqlParameter("@date", date))
                .FirstOrDefaultAsync();

        if (seq == null)
        {
            seq = new STKNumberSequence
            {
                SequenceDate = date,
                LastSequence = 0 // Will be incremented to 1
            };
            await _context.STKNumberSequences.AddAsync(seq);
            // We need to save changes here to ensure the row exists for locking in subsequent calls if we were doing this differently,
            // but since we are in a transaction scope from the service, adding it to the context is enough.
            // However, the locking logic implies we expect it to be there. 
            // If it's new, we don't need to lock it, we just insert.
        }

        return seq;
    }
}
