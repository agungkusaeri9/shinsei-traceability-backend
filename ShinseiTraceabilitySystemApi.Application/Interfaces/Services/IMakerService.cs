using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IMakerService
{
    Task<PaginatedList<MakerDto>> GetAllAsync(MakerFilter filter);
    Task<List<MakerDto>> GetAllWithoutPagination(MakerFilter filter);
    Task<MakerDto> CreateAsync(MakerCreateDto dto);
    Task<MakerDto?> GetByIdAsync(int id);
    Task<MakerDto?> UpdateAsync(int id, MakerUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
