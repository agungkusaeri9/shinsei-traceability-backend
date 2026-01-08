using ShinseiTraceabilitySystemApi.Domain.Entites;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories
{
    public interface IAuthRepository
    {
        Task AddRefreshTokenAsync(RefreshToken refreshToken);
        Task<RefreshToken?> GetRefreshTokenAsync(string token);
        Task RemoveRefreshTokenAsync(RefreshToken token);
        Task RemoveRefreshTokenByIdAsync(int id);
        Task RemoveRefreshTokensByUserIdAsync(int userId);
    }
}
