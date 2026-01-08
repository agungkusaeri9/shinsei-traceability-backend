using Mapster;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;
    public RoleService(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }
    public async Task<List<RoleDto>> GetAllWithoutPagination()
    {
        var providers = await _roleRepository.GetAllAsync(
            orderBy: q => q.OrderBy(x => x.Name)
        );
        var roleDtos = providers.Adapt<List<RoleDto>>();
        return roleDtos;
    }
}