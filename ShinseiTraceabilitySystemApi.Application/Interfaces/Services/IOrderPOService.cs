using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IOrderPOService
{
    Task<PaginatedList<OrderPODto>> SearchAsync(string? query, int page, int limit);
    Task<PaginatedList<OrderPODto>> GetAllAsync(BaseFilter filter);
    Task<List<OrderPODto>> GetAllWithoutPagination(BaseFilter filter);
    Task<OrderPODto> GetByIdAsync(int id);
    Task<OrderPODto> CreateAsync(OrderPOCreateDto dto);
    Task<OrderPODto?> UpdateAsync(int id, OrderPOUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
