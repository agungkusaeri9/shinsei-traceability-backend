using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IProductService
{
    Task<PaginatedList<ProductDto>> GetAllAsync(ProductFilter filter);
    Task<List<ProductDto>> GetAllWithoutPagination(ProductFilter filter);
    Task<PaginatedList<ProductStkDto>> GetProductStksAsync(ProductFilter filter);
    Task<ProductStkDto> GetProductStkByIdAsync(int id);
    Task<ProductDto> CreateAsync(ProductCreateDto dto);
    Task<ProductDto?> GetByIdAsync(int id);
    Task<ProductDto?> UpdateAsync(int id, ProductUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
