using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IOrderItemService
{
    Task<PaginatedList<OrderItemDto>> GetAllAsync(OrderItemFilter filter);
    Task<List<OrderItemDto>> GetAllWithoutPagination(OrderItemFilter filter);
    Task<OrderItemDto> GetByIdAsync(int id);
    Task<OrderItemDto> CreateAsync(OrderItemCreateDto dto);
    Task<OrderItemDto?> UpdateAsync(int id, OrderItemUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
