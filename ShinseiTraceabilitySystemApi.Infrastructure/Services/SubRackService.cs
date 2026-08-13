using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class SubRackService : ISubRackService
{
    private readonly ILocationRepository _locationRepo;

    public SubRackService(ILocationRepository locationRepo)
    {
        _locationRepo = locationRepo;
    }

    public async Task<PaginatedList<SubRackDto>> GetAllAsync(SubRackFilter filter)
    {
        var data = await _locationRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)) &&
                         (!filter.RackId.HasValue || x.ParentLocationId == filter.RackId.Value) &&
                         (x.Level == "SHELF" || x.Level == "SUBRACK"),
            orderBy: q => q.OrderBy(x => x.Name),
            includeProperties: "ParentLocation,ChildLocations,ChildLocations.PartLocations.Part"
        );
        var dtoList = data.Items.Adapt<List<SubRackDto>>();
        return new PaginatedList<SubRackDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<SubRackDto>> GetAllWithoutPagination(SubRackFilter filter)
    {
        var data = await _locationRepo.GetAllAsync(
            filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)) &&
                         (!filter.RackId.HasValue || x.ParentLocationId == filter.RackId.Value) &&
                         (x.Level == "SHELF" || x.Level == "SUBRACK"),
            orderBy: q => q.OrderBy(x => x.Name),
            includeProperties: "ParentLocation,ChildLocations,ChildLocations.PartLocations.Part"
        );
        return data.Adapt<List<SubRackDto>>();
    }

    public async Task<SubRackDto?> GetByIdAsync(int id)
    {
        // Actually RackService.GetByIdAsync calls _rackRepo.GetByIdAsync(id).
        
        // Let's use GetByAsync to be safe if we want Rack info.
        var entity = await _locationRepo.GetByAsync(
            predicate: x => x.Id == id,
            includeProperties: "ParentLocation"
        );

        if (entity == null) throw new KeyNotFoundException("SubRack not found.");

        return entity.Adapt<SubRackDto>();
    }

    public async Task<SubRackDto> CreateAsync(SubRackCreateDto dto)
    {
        var rackExists = await _locationRepo.GetByIdAsync(dto.RackId);
        if (rackExists == null) throw new KeyNotFoundException("Rack not found.");
        
        var check = await _locationRepo.GetByAsync(x => x.Name == dto.Name && x.ParentLocationId == dto.RackId);
        if (check != null) throw new InvalidCastException("SubRack with the same name already exists.");

        var entity = dto.Adapt<Location>();
        entity.Level = "SUBRACK";
        entity.ParentLocationId = dto.RackId;
        var savedEntity = await _locationRepo.AddAsync(entity);
        
        // Load Rack for return DTO if needed, or just return basic info.
        // savedEntity.Rack = rackExists; 
        
        return savedEntity.Adapt<SubRackDto>();
    }

    public async Task<SubRackDto?> UpdateAsync(int id, SubRackUpdateDto dto)
    {
        var existing = await _locationRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("SubRack not found.");

        var rackExists = await _locationRepo.GetByIdAsync(dto.RackId);
        if (rackExists == null) throw new KeyNotFoundException("Rack not found.");

        var duplicate = await _locationRepo.GetByAsync(x => x.Name == dto.Name && x.ParentLocationId == dto.RackId && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("SubRack with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        
        var updatedEntity = await _locationRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<SubRackDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _locationRepo.GetByAsync(
            x => x.Id == id,
            includeProperties: "ChildLocations"
        );
        if (existing == null) throw new KeyNotFoundException("SubRack not found.");
        
        if (existing.ChildLocations != null && existing.ChildLocations.Any())
        {
            foreach (var bin in existing.ChildLocations.ToList())
            {
                await _locationRepo.DeleteAsync(bin);
            }
        }

        await _locationRepo.DeleteAsync(existing);
        return true;
    }
}
