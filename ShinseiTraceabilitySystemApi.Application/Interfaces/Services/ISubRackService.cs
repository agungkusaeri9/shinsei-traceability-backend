using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ISubRackService
{
    Task<PaginatedList<SubRackDto>> GetAllAsync(SubRackFilter filter);
    Task<List<SubRackDto>> GetAllWithoutPagination(SubRackFilter filter);
    Task<SubRackDto?> GetByIdAsync(int id);
    Task<SubRackDto> CreateAsync(SubRackCreateDto dto);
    Task<SubRackDto?> UpdateAsync(int id, SubRackUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
