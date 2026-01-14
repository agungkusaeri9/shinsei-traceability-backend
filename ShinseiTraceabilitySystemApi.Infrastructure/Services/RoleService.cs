using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;

    public RoleService(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<PaginatedList<RoleDto>> GetAllAsync(RoleFilter filter)
    {
        var data = await _roleRepository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         x.Description!.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id)
        );

        var dtoList = data.Items.Adapt<List<RoleDto>>();
        return new PaginatedList<RoleDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<RoleDto>> GetAllWithoutPagination(RoleFilter filter)
    {
        var roles = await _roleRepository.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         x.Description!.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Name)
        );

        var roleDtos = roles.Adapt<List<RoleDto>>();
        return roleDtos;
    }

    public async Task<RoleDto> CreateAsync(RoleCreateDto dto)
    {
        var entity = dto.Adapt<Role>();

        var existing = await _roleRepository.GetByAsync(x => x.Name == entity.Name);
        if (existing != null)
        {
            throw new InvalidCastException("Role already exists.");
        }

        var savedEntity = await _roleRepository.AddAsync(entity);
        return savedEntity.Adapt<RoleDto>();
    }

    public async Task<RoleDto?> GetByIdAsync(int id)
    {
        var result = await _roleRepository.GetByIdAsync(id);
        if (result == null) throw new KeyNotFoundException("Role not found.");

        return result.Adapt<RoleDto?>();
    }

    public async Task<RoleDto?> UpdateAsync(int id, RoleUpdateDto dto)
    {
        var existing = await _roleRepository.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Role not found.");

        var duplicate = await _roleRepository.GetByAsync(x =>
            x.Name == dto.Name &&
            x.Id != id);

        if (duplicate != null)
        {
            throw new InvalidOperationException("Role with this name already exists.");
        }

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;

        var updatedEntity = await _roleRepository.UpdateAsync(existing);
        return updatedEntity.Adapt<RoleDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _roleRepository.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("Role not found.");

        await _roleRepository.DeleteAsync(existing);
        return true;
    }
}
