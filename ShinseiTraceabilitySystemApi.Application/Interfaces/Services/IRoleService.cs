using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IRoleService
{
    Task<List<RoleDto>> GetAllWithoutPagination();
}