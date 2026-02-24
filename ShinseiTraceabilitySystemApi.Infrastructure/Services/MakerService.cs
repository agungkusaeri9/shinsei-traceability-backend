using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class MakerService : IMakerService
{
    private readonly IMakerRepository _makerRepo;

    public MakerService(IMakerRepository makerRepo)
    {
        _makerRepo = makerRepo;
    }

    public async Task<PaginatedList<MakerDto>> GetAllAsync(MakerFilter filter)
    {
        var data = await _makerRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Code.Contains(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         (x.Address != null && x.Address.Contains(filter.Search)) ||
                         (x.Phone != null && x.Phone.Contains(filter.Search)) ||
                         (x.Fax != null && x.Fax.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        var dtoList = data.Items.Adapt<List<MakerDto>>();
        return new PaginatedList<MakerDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<MakerDto> CreateAsync(MakerCreateDto dto)
    {
        var entity = dto.Adapt<Maker>();
        var check = await _makerRepo.GetByAsync(x => x.Code == entity.Code);
        if (check != null) throw new InvalidCastException("Maker already exists.");

        var savedEntity = await _makerRepo.AddAsync(entity);
        return savedEntity.Adapt<MakerDto>();
    }

    public async Task<MakerDto?> GetByIdAsync(int id)
    {
        var result = await _makerRepo.GetByIdAsync(id);
        if (result == null) throw new KeyNotFoundException("Maker not found.");

        return result.Adapt<MakerDto?>();
    }

    public async Task<MakerDto?> UpdateAsync(int id, MakerUpdateDto dto)
    {
        var existing = await _makerRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Maker not found.");

        var duplicate = await _makerRepo.GetByAsync(x =>
            x.Code == dto.Code &&
            x.Id != id);
        if (duplicate != null)
            throw new InvalidOperationException("Maker already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _makerRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<MakerDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _makerRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("Maker not found.");
        await _makerRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<List<MakerDto>> GetAllWithoutPagination(MakerFilter filter)
    {
        var makers = await _makerRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Code.Contains(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         (x.Address != null && x.Address.Contains(filter.Search)) ||
                         (x.Phone != null && x.Phone.Contains(filter.Search)) ||
                         (x.Fax != null && x.Fax.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Name)
        );
        return makers.Adapt<List<MakerDto>>();
    }
}
