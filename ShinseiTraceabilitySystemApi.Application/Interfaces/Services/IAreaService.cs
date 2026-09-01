using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IAreaService
{
    Task<PaginatedList<AreaDto>> GetAllAsync(AreaFilter filter);
    Task<List<AreaDto>> GetAllWithoutPagination(AreaFilter filter);
    Task<AreaDto> GetByIdAsync(int id);
    Task<AreaDto> CreateAsync(AreaCreateDto dto);
    Task<AreaDto?> UpdateAsync(int id, AreaUpdateDto dto);
    Task DeleteAsync(int id);
    Task<bool> IsWarehouseAreaAsync(string? areaName);
    Task<bool> IsWarehouseAreaAsync(int areaId);
    Task<bool> IsReceivingAreaAsync(string? areaName);
    Task<bool> IsReceivingAreaAsync(int areaId);
    Task<bool> IsWarehouseOrReceivingAreaAsync(string? areaName);
    Task<bool> IsWarehouseOrReceivingAreaAsync(int areaId);
}
