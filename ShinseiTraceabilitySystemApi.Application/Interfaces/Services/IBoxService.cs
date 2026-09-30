using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IBoxService
{
    Task<PaginatedList<BoxDto>> GetAllAsync(BaseFilter filter);
    Task<List<BoxDto>> GetAllWithoutPagination(BaseFilter filter);
    Task<BoxDto> GetByIdAsync(int id);
    Task<BoxDto> CreateAsync(BoxCreateDto dto);
    Task<BoxDto?> UpdateAsync(int id, BoxUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<BoxDto>> GetByPONumberAsync(string poNumber);
}