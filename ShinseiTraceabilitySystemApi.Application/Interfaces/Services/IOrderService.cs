using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IOrderService
{
    Task<PaginatedList<OrderDto>> GetAllAsync(OrderFilter filter);
    Task<List<OrderDto>> GetAllWithoutPagination(OrderFilter filter);
    Task<OrderDto> GetByIdAsync(int id);
    Task<OrderDto> CreateByPartAsync(OrderCreateByPartDto dto);
    Task<OrderDto> CreateByModelAsync(OrderCreateByModelDto dto);
    Task<OrderDto?> UpdateAsync(int id, OrderUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
