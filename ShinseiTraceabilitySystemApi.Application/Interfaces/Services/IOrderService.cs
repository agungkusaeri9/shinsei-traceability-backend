using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IOrderService
{
    Task<PaginatedList<OrderSimpleDto>> GetAllAsync(OrderFilter filter);
    Task<List<OrderSimpleDto>> GetAllWithoutPagination(OrderFilter filter);
    Task<OrderDto> GetByIdAsync(int id);
    Task<OrderDto> GetByOrderNumberAsync(string orderNumber);
    Task<OrderCombinedRequirementsDto> GetByOrderNumbersAsync(IEnumerable<string> orderNumbers);
    Task<OrderDto> CreateByPartAsync(OrderCreateByPartDto dto);
    Task<OrderDto> CreateByPartRequirementAsync(OrderCreateByPartRequirementDto dto);
    Task<OrderDto> CreateByProductAsync(OrderCreateByProductDto dto);
    Task<OrderDto> CreateByProductWithPartsAsync(OrderCreateByProductWithPartsDto dto);
    Task<OrderDto> UpdateByPartAsync(int id, OrderUpdateByPartDto dto);
    Task<OrderDto> UpdateByProductAsync(int id, OrderUpdateByProductDto dto);
    Task<SmtGetOrderResponseDto> GetByLotNumber(string lotNumber, int productId);
    Task<bool> DeleteAsync(int id);
    Task<bool> DeleteOrderItemAsync(int orderId, int orderItemId, string reason);
}
