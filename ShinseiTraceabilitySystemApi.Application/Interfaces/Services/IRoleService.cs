using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IRoleService
{
    Task<PaginatedList<RoleDto>> GetAllAsync(RoleFilter filter);
    Task<List<RoleDto>> GetAllWithoutPagination(RoleFilter filter);
    Task<RoleDto> CreateAsync(RoleCreateDto dto);
    Task<RoleDto?> GetByIdAsync(int id);
    Task<RoleDto?> UpdateAsync(int id, RoleUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
