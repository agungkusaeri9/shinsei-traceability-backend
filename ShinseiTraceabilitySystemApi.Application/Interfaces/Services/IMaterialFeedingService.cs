using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IMaterialFeedingService
{
    Task<PaginatedList<MaterialFeedingDto>> GetAllAsync(MaterialFeedingFilter filter);
    Task<List<MaterialFeedingDto>> GetAllWithoutPagination(MaterialFeedingFilter filter);
    Task<MaterialFeedingDto> GetByIdAsync(int id);
    Task<MaterialFeedingDto> CreateAsync(MaterialFeedingCreateDto dto);
    Task<List<MaterialFeedingDto>> CreateByOrderNumbersAsync(MaterialFeedingCreateByOrderNumbersDto dto);
    Task<MaterialFeedingDto?> UpdateAsync(int id, MaterialFeedingUpdateDto dto);
    Task DeleteAsync(int id);
}
