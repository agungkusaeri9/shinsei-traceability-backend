using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IModelService
{
    Task<PaginatedList<ModelDto>> GetAllAsync(ModelFilter filter);
    Task<List<ModelDto>> GetAllWithoutPagination(ModelFilter filter);
    Task<ModelDto> CreateAsync(ModelCreateDto dto);
    Task<ModelDto?> GetByIdAsync(int id);
    Task<ModelDto?> UpdateAsync(int id, ModelUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
