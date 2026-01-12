using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IRackService
{
    Task<PaginatedList<RackDto>> GetAllAsync(Pagination pagination);
    Task<RackDto> CreateAsync(RackCreateDto dto);
    Task<RackDto?> GetByIdAsync(int id);
    Task<RackDto?> UpdateAsync(int id, RackUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<RackDto>> GetAllWithoutPagination();
}
