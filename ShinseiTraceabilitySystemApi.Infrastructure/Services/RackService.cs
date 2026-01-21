using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class RackService : IRackService
{
    private readonly IRackRepository _rackRepo;

    public RackService(IRackRepository rackRepo)
    {
        _rackRepo = rackRepo;
    }

    public async Task<PaginatedList<RackDto>> GetAllAsync(RackFilter filter)
    {
        var data = await _rackRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name!.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "SubRacks"
        );
        var dtoList = data.Items.Adapt<List<RackDto>>();
        return new PaginatedList<RackDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<RackDto> CreateAsync(RackCreateDto dto)
    {
        var entity = dto.Adapt<Rack>();
        var check = await _rackRepo.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Rack already exists.");
        
        var savedEntity = await _rackRepo.AddAsync(entity);
        return savedEntity.Adapt<RackDto>();
    }

    public async Task<RackDto?> GetByIdAsync(int id)
    {
        var result = await _rackRepo.GetByIdAsync(id);
        if (result == null) throw new KeyNotFoundException("Rack not found.");

        return result.Adapt<RackDto?>();
    }

    public async Task<RackDto?> UpdateAsync(int id, RackUpdateDto dto)
    {
        var existing = await _rackRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Rack not found.");
        
        var duplicate = await _rackRepo.GetByAsync(x =>
            x.Name == dto.Name &&
            x.Id != id);
            
        if (duplicate != null)
            throw new InvalidOperationException("Rack with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _rackRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<RackDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _rackRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("Rack not found.");
        await _rackRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<List<RackDto>> GetAllWithoutPagination(RackFilter filter)
    {
        var racks = await _rackRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) || x.Name!.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Name),
            includeProperties: "SubRacks"
        );
        return racks.Adapt<List<RackDto>>();
    }
}
