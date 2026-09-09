using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Extentions;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class PrinterConfigService : IPrinterConfigService
{
    private readonly IPrinterConfigRepository _printerConfigRepository;
    private readonly IAreaRepository _areaRepository;

    public PrinterConfigService(IPrinterConfigRepository printerConfigRepository, IAreaRepository areaRepository)
    {
        _printerConfigRepository = printerConfigRepository;
        _areaRepository = areaRepository;
    }

    public async Task<PaginatedList<PrinterConfigDto>> GetAllAsync(PrinterConfigFilter filter)
    {
        var data = await _printerConfigRepository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) || x.IP.Contains(filter.Search) || x.Area.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "Area"
        );
        var dtoList = data.Items.Adapt<List<PrinterConfigDto>>();
        return new PaginatedList<PrinterConfigDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<PrinterConfigDto>> GetAllWithoutPagination(PrinterConfigFilter filter)
    {
        var data = await _printerConfigRepository.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) || x.IP.Contains(filter.Search) || x.Area.Name.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "Area"
        );
        return [.. data.Select(d => new PrinterConfigDto
        {
            Id = d.Id,
            IP = d.IP,
            AreaName = d.Area.Name,
            AreaId = d.AreaId,
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt
        })];
    }

    public async Task<PrinterConfigDto> GetByIdAsync(int id)
    {
        var entity = await _printerConfigRepository.GetByAsync(x => x.Id == id, "Area");
        if (entity == null) throw new KeyNotFoundException("Printer config not found.");
        return entity.Adapt<PrinterConfigDto>();
    }

    public async Task<PrinterConfigDto> CreateAsync(PrinterConfigCreateDto dto)
    {
        var area = await _areaRepository.GetByIdAsync(dto.AreaId);
        if (area == null) throw new KeyNotFoundException($"Area with ID {dto.AreaId} not found.");

        var entity = dto.Adapt<PrinterConfig>();
        var check = await _printerConfigRepository.GetByAsync(x => x.AreaId == entity.AreaId);
        if (check != null) throw new ConflictException("Printer config for this area already exists.");

        var savedEntity = await _printerConfigRepository.AddAsync(entity);
        return savedEntity.Adapt<PrinterConfigDto>();
    }

    public async Task<PrinterConfigDto?> UpdateAsync(int id, PrinterConfigUpdateDto dto)
    {
        var existingEntity = await _printerConfigRepository.GetByIdAsync(id);
        if (existingEntity == null) throw new KeyNotFoundException("Printer config not found.");

        var area = await _areaRepository.GetByIdAsync(dto.AreaId);
        if (area == null) throw new KeyNotFoundException($"Area with ID {dto.AreaId} not found.");

        var duplicate = await _printerConfigRepository.GetByAsync(x => x.AreaId == dto.AreaId && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("Printer config for this area already exists.");

        dto.Adapt(existingEntity);
        existingEntity.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _printerConfigRepository.UpdateAsync(existingEntity);
        return updatedEntity.Adapt<PrinterConfigDto>();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _printerConfigRepository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException("Printer config not found.");
        await _printerConfigRepository.DeleteAsync(entity);
    }
}
