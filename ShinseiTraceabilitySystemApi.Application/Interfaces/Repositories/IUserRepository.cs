using ShinseiTraceabilitySystemApi.Domain.Entites;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories
{
    public interface IUserRepository : IGenericRepository<User>
    {
        //Task<bool> UserHasPinAsync(int userId);
        //Task<User> GetUserWithPinAsync(int userId);
    }
}
