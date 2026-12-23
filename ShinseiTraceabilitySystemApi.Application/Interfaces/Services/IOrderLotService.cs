using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IOrderLotService
{
    Task<PaginatedList<OrderLotListDto>> GetAllAsync(int page, int limit, string? search = null);
    Task<PaginatedList<OrderLotDto>> SearchAsync(string? query, int page, int limit);
    Task<List<OrderLotProductDto>> GetListProductAsync(string lotNumber);
    Task<List<OrderLotProductCodeGroupDto>> GetProductsGroupedByCodeAsync(string lotNumber);
    Task<List<PartHistoryGroupDto>> GetStkHistoryAsync(string lotNumber, int productId);
    Task<int> ResolveOrderLotIdAsync(string? lotNumber);
    Task<int> ResolveOrderLotProductIdAsync(int lotId, int productId, int? quantity);
    Task<OrderLot?> GetByLotNumberAsync(string lotNumber);
}
