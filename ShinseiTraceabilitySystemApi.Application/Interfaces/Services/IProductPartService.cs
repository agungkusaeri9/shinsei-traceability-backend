using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IProductPartService
{
    Task<PaginatedList<ProductPartDto>> GetAllAsync(ProductPartFilter filter);
    Task<List<ProductPartDto>> CreateAsync(List<ProductPartCreateDto> dtos);
    Task<ProductPartDto?> GetByIdAsync(int id);
    Task<ProductPartDto?> UpdateAsync(int id, ProductPartUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
