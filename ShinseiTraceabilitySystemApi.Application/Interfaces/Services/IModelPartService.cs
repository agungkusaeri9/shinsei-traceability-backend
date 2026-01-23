using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IModelPartService
    {
        Task<PaginatedList<ModelPartDto>> GetAllAsync(ModelPartFilter filter);
        Task<List<ModelPartDto>> GetAllWithoutPagination(ModelPartFilter filter);
        Task<ModelPartDto> CreateAsync(ModelPartCreateDto dto);
        Task<ModelPartDto?> GetByIdAsync(int id);
        Task<ModelPartDto?> UpdateAsync(int id, ModelPartUpdateDto dto);
        Task<bool> DeleteAsync(int id);
    }
}
