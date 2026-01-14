using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class LineService : ILineService
{
    private readonly ILineRepository _lineRepo;

    public LineService(ILineRepository lineRepo)
    {
        _lineRepo = lineRepo;
    }

    public async Task<PaginatedList<LineDto>> GetAllAsync(LineFilter filter)
    {
        var data = await _lineRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        var dtoList = data.Items.Adapt<List<LineDto>>();
        return new PaginatedList<LineDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<LineDto> CreateAsync(LineCreateDto dto)
    {
        var entity = dto.Adapt<Line>();
        var check = await _lineRepo.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Line already exists.");

        var savedEntity = await _lineRepo.AddAsync(entity);
        return savedEntity.Adapt<LineDto>();
    }

    public async Task<LineDto?> GetByIdAsync(int id)
    {
        var result = await _lineRepo.GetByIdAsync(id);
        if (result == null) throw new KeyNotFoundException("Line not found.");

        return result.Adapt<LineDto?>();
    }

    public async Task<LineDto?> UpdateAsync(int id, LineUpdateDto dto)
    {
        var existing = await _lineRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Line not found.");

        var duplicate = await _lineRepo.GetByAsync(x =>
            x.Name == dto.Name &&
            x.Id != id);

        if (duplicate != null)
            throw new InvalidOperationException("Line with this name already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _lineRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<LineDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _lineRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("Line not found.");
        await _lineRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<List<LineDto>> GetAllWithoutPagination(LineFilter filter)
    {
        var lines = await _lineRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) || x.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Name)
        );
        return lines.Adapt<List<LineDto>>();
    }
}

