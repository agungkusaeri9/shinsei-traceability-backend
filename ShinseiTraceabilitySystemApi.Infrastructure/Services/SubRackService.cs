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
    private readonly ISubRackRepository _subRackRepo;
    private readonly IRackRepository _rackRepo;

    public SubRackService(ISubRackRepository subRackRepo, IRackRepository rackRepo)
    {
        _subRackRepo = subRackRepo;
        _rackRepo = rackRepo;
    }

    public async Task<PaginatedList<SubRackDto>> GetAllAsync(SubRackFilter filter)
    {
        var data = await _subRackRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)) &&
                         (!filter.RackId.HasValue || x.RackId == filter.RackId.Value),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Rack"
        );
        var dtoList = data.Items.Adapt<List<SubRackDto>>();
        return new PaginatedList<SubRackDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<SubRackDto>> GetAllWithoutPagination(SubRackFilter filter)
    {
        var data = await _subRackRepo.GetAllAsync(
            filter: x => (string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search)) &&
                         (!filter.RackId.HasValue || x.RackId == filter.RackId.Value),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Rack"
        );
        return data.Adapt<List<SubRackDto>>();
    }

    public async Task<SubRackDto?> GetByIdAsync(int id)
    {
        var result = await _subRackRepo.GetByIdAsync(id); // Generic Repo might not support include string in GetByIdAsync directly depending on implementation.
        // Usually generic repo GetById doesn't include navigation properties unless overloaded.
        // RackService used GetByIdAsync without include, then Adapt. Rack doesn't have parents usually fetched.
        // SubRack has Rack. I might need to use GetByAsync or just rely on lazy loading (if enabled) or accept null Rack in DTO if not eager loaded.
        // Let's check GenericRepository implementation later. For now, let's assume standard behavior.
        // If needed, I can use GetByAsync(x => x.Id == id, includeProperties: "Rack").
        
        // Actually RackService.GetByIdAsync calls _rackRepo.GetByIdAsync(id).
        
        // Let's use GetByAsync to be safe if we want Rack info.
        var entity = await _subRackRepo.GetByAsync(
            predicate: x => x.Id == id,
            includeProperties: "Rack"
        );

        if (entity == null) throw new KeyNotFoundException("SubRack not found.");

        return entity.Adapt<SubRackDto>();
    }

    public async Task<SubRackDto> CreateAsync(SubRackCreateDto dto)
    {
        var rackExists = await _rackRepo.GetByIdAsync(dto.RackId);
        if (rackExists == null) throw new KeyNotFoundException("Rack not found.");

        var check = await _subRackRepo.GetByAsync(x => x.Name == dto.Name);
        if (check != null) throw new InvalidCastException("SubRack with the same name already exists.");

        var entity = dto.Adapt<SubRack>();
        var savedEntity = await _subRackRepo.AddAsync(entity);
        
        // Load Rack for return DTO if needed, or just return basic info.
        // savedEntity.Rack = rackExists; 
        
        return savedEntity.Adapt<SubRackDto>();
    }

    public async Task<SubRackDto?> UpdateAsync(int id, SubRackUpdateDto dto)
    {
        var existing = await _subRackRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("SubRack not found.");

        var rackExists = await _rackRepo.GetByIdAsync(dto.RackId);
        if (rackExists == null) throw new KeyNotFoundException("Rack not found.");

        var duplicate = await _subRackRepo.GetByAsync(x => x.Name == dto.Name && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("SubRack with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        
        var updatedEntity = await _subRackRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<SubRackDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _subRackRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("SubRack not found.");
        
        await _subRackRepo.DeleteAsync(existing);
        return true;
    }
}
