using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using Microsoft.Extensions.Logging;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class RackService : IRackService
{
    private readonly ILocationRepository _locationRepo;

    public RackService(ILocationRepository locationRepo)
    {
        _locationRepo = locationRepo;
    }

    public async Task<PaginatedList<RackDto>> GetAllAsync(RackFilter filter)
    {
        var data = await _locationRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => (string.IsNullOrEmpty(filter.Search) ||
                         x.Name!.Contains(filter.Search)) &&
                         (!filter.AreaId.HasValue || x.AreaId == filter.AreaId.Value) &&
                         (string.IsNullOrEmpty(filter.Type) || x.Type == filter.Type) &&
                         x.Level == "RACK",
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ChildLocations,Area"
        );
        var dtoList = data.Items.Adapt<List<RackDto>>();
        return new PaginatedList<RackDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<RackDto> CreateAsync(RackCreateDto dto)
    {
        var entity = dto.Adapt<Location>();
        entity.Level = "RACK";
        var check = await _locationRepo.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Rack already exists.");
        
        var savedEntity = await _locationRepo.AddAsync(entity);
        return savedEntity.Adapt<RackDto>();
    }

    public async Task<RackDto?> GetByIdAsync(int id)
    {
        var result = await _locationRepo.GetByAsync(x => x.Id == id, includeProperties: "ChildLocations,Area");
        if (result == null) throw new KeyNotFoundException("Rack not found.");
        if (result.Level != "RACK") throw new InvalidOperationException("Rack number is not valid.");

        return result.Adapt<RackDto?>();
    }

    public async Task<RackDto?> UpdateAsync(int id, RackUpdateDto dto)
    {
        var existing = await _locationRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Rack not found.");
        if (existing.Level != "RACK") throw new InvalidOperationException("Rack number is not valid.");
        
        var duplicate = await _locationRepo.GetByAsync(x =>
            x.Name == dto.Name &&
            x.Id != id);
            
        if (duplicate != null)
            throw new InvalidOperationException("Rack with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _locationRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<RackDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _locationRepo.GetByAsync(
            x => x.Id == id,
            includeProperties: "ChildLocations,ChildLocations.ChildLocations"
        );
        if (existing == null) throw new KeyNotFoundException("Rack not found.");
        if (existing.Level != "RACK") throw new InvalidOperationException("Rack number is not valid.");

        if (existing.ChildLocations != null && existing.ChildLocations.Any())
        {
            foreach (var shelf in existing.ChildLocations.ToList())
            {
                if (shelf.ChildLocations != null && shelf.ChildLocations.Any())
                {
                    foreach (var bin in shelf.ChildLocations.ToList())
                    {
                        await _locationRepo.DeleteAsync(bin);
                    }
                }
                await _locationRepo.DeleteAsync(shelf);
            }
        }

        await _locationRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<List<RackDto>> GetAllWithoutPagination(RackFilter filter)
    {
        var racks = await _locationRepo.GetAllAsync(
            filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name!.Contains(filter.Search)) &&
                         (!filter.AreaId.HasValue || x.AreaId == filter.AreaId.Value) &&
                         (string.IsNullOrEmpty(filter.Type) || x.Type == filter.Type) &&
                         x.Level == "RACK",
            orderBy: q => q.OrderBy(x => x.Name),
            includeProperties: "ChildLocations,Area"
        );
        return racks.Adapt<List<RackDto>>();
    }
}
