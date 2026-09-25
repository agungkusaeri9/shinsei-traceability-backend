using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class BoxService : IBoxService
{
    private readonly IGenericRepository<Box> _boxRepository;

    public BoxService(IGenericRepository<Box> boxRepository)
    {
        _boxRepository = boxRepository;
    }

    public async Task<PaginatedList<BoxDto>> GetAllAsync(BaseFilter filter)
    {
        var data = await _boxRepository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        var dtoList = data.Items.Adapt<List<BoxDto>>();
        return new PaginatedList<BoxDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<BoxDto>> GetAllWithoutPagination(BaseFilter filter)
    {
        var data = await _boxRepository.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        return data.Adapt<List<BoxDto>>();
    }

    public async Task<BoxDto> GetByIdAsync(int id)
    {
        var entity = await _boxRepository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException("Box not found.");
        return entity.Adapt<BoxDto>();
    }

    public async Task<BoxDto> CreateAsync(BoxCreateDto dto)
    {
        var entity = dto.Adapt<Box>();
        var check = await _boxRepository.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Box already exists.");

        var saved = await _boxRepository.AddAsync(entity);
        return saved.Adapt<BoxDto>();
    }

    public async Task<BoxDto?> UpdateAsync(int id, BoxUpdateDto dto)
    {
        var existing = await _boxRepository.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Box not found.");

        var duplicate = await _boxRepository.GetByAsync(x => x.Name == dto.Name && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("Box with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updated = await _boxRepository.UpdateAsync(existing);
        return updated.Adapt<BoxDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _boxRepository.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Box not found.");
        await _boxRepository.DeleteAsync(existing);
        return true;
    }
}