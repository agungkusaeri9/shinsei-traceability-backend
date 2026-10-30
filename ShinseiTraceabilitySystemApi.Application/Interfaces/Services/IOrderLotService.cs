using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IOrderLotService
{
    Task<PaginatedList<OrderLotDto>> SearchAsync(string? query, int page, int limit);
    Task<List<OrderLotProductDto>> GetListProductAsync(string lotNumber);
    Task<int> ResolveOrderLotIdAsync(string? lotNumber);
    Task<OrderLot?> GetByLotNumberAsync(string lotNumber);
}
