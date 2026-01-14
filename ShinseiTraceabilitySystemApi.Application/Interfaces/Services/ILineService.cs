using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ILineService
{
    Task<PaginatedList<LineDto>> GetAllAsync(LineFilter filter);
    Task<LineDto> CreateAsync(LineCreateDto dto);
    Task<LineDto?> GetByIdAsync(int id);
    Task<LineDto?> UpdateAsync(int id, LineUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<LineDto>> GetAllWithoutPagination(LineFilter filter);
}

