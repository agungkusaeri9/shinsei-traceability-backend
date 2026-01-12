using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IRackService
{
    Task<PaginatedList<RackDto>> GetAllAsync(RackFilter filter);
    Task<RackDto> CreateAsync(RackCreateDto dto);
    Task<RackDto?> GetByIdAsync(int id);
    Task<RackDto?> UpdateAsync(int id, RackUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<RackDto>> GetAllWithoutPagination(RackFilter filter);
}
