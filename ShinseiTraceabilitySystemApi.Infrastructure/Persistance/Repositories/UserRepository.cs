using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        public UserRepository(AppDbContext context) : base(context) { }

        //public async Task<bool> UserHasPinAsync(int userId)
        //{
        //    return await _context.Users
        //        .AnyAsync(u => u.Id == userId && u.Pin != null);
        //}

        //public async Task<User?> GetUserWithPinAsync(int userId)
        //{
        //    return await _context.Users
        //        .Include(u => u.Pin)
        //        .FirstOrDefaultAsync(u => u.Id == userId);
        //}
    }

}
