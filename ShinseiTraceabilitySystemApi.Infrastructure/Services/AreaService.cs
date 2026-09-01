using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class AreaService : IAreaService
{
    private readonly IAreaRepository _areaRepository;

    public AreaService(IAreaRepository areaRepository)
    {
        _areaRepository = areaRepository;
    }

    public async Task<PaginatedList<AreaDto>> GetAllAsync(AreaFilter filter)
    {
        var data = await _areaRepository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        var dtoList = data.Items.Adapt<List<AreaDto>>();
        return new PaginatedList<AreaDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<AreaDto>> GetAllWithoutPagination(AreaFilter filter)
    {
        var data = await _areaRepository.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        return data.Adapt<List<AreaDto>>();
    }

    public async Task<AreaDto> GetByIdAsync(int id)
    {
        var entity = await _areaRepository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException("Area not found.");
        return entity.Adapt<AreaDto>();
    }

    public async Task<AreaDto> CreateAsync(AreaCreateDto dto)
    {
        var entity = dto.Adapt<Area>();
        var check = await _areaRepository.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Area already exists.");

        var savedEntity = await _areaRepository.AddAsync(entity);
        return savedEntity.Adapt<AreaDto>();
    }

    public async Task<AreaDto?> UpdateAsync(int id, AreaUpdateDto dto)
    {
        var existingEntity = await _areaRepository.GetByIdAsync(id);
        if (existingEntity == null) throw new KeyNotFoundException("Area not found.");

        var duplicate = await _areaRepository.GetByAsync(x => x.Name == dto.Name && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("Area with this name already exists.");

        dto.Adapt(existingEntity);
        existingEntity.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _areaRepository.UpdateAsync(existingEntity);
        return updatedEntity.Adapt<AreaDto>();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _areaRepository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException("Area not found.");
        await _areaRepository.DeleteAsync(entity);
    }

    public async Task<bool> IsWarehouseAreaAsync(string? areaName)
    {
        if (string.IsNullOrWhiteSpace(areaName)) return false;

        var lower = areaName.Trim().ToLowerInvariant();
        return lower == "warehouse" ||
               lower == "warehouse 1" ||
               lower == "warehouse 2" ||
               lower == "warehouse1" ||
               lower == "warehouse2" ||
               lower.Contains("warehouse") ||
               lower.StartsWith("wh");
    }

    public async Task<bool> IsWarehouseAreaAsync(int areaId)
    {
        var area = await _areaRepository.GetByIdAsync(areaId);
        if (area == null) return false;

        return await IsWarehouseAreaAsync(area.Name);
    }

    public async Task<bool> IsReceivingAreaAsync(string? areaName)
    {
        if (string.IsNullOrWhiteSpace(areaName)) return false;

        var lower = areaName.Trim().ToLowerInvariant();
        return lower == "receiving" ||
               lower.Contains("receiving") ||
               lower.Contains("penerimaan");
    }

    public async Task<bool> IsReceivingAreaAsync(int areaId)
    {
        var area = await _areaRepository.GetByIdAsync(areaId);
        if (area == null) return false;

        return await IsReceivingAreaAsync(area.Name);
    }

    public async Task<bool> IsWarehouseOrReceivingAreaAsync(string? areaName)
    {
        return await IsWarehouseAreaAsync(areaName) || await IsReceivingAreaAsync(areaName);
    }

    public async Task<bool> IsWarehouseOrReceivingAreaAsync(int areaId)
    {
        var area = await _areaRepository.GetByIdAsync(areaId);
        if (area == null) return false;

        return await IsWarehouseOrReceivingAreaAsync(area.Name);
    }
}
