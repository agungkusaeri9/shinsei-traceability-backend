using ShinseiTraceabilitySystemApi.Application.Dtos.Auth;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IJwtService
    {
        AccessTokenResponseDto GenerateToken(User user);
    }
}
