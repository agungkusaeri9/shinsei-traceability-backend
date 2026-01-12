using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IUserService
    {
        Task<PaginatedList<UserPinSimpleDto>> GetAllAsync(BaseFilter filter);
        Task<UserSimpleDto> CreateAsync(UserCreateDto dto);
        Task<UserSimpleDto?> GetByIdAsync(int id);
        Task<UserSimpleDto?> UpdateAsync(int id, UserUpdateDto dto);
        Task<bool> DeleteAsync(int id);
    }
}
