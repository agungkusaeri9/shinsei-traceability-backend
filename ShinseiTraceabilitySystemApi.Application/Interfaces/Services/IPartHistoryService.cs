using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPartHistoryService
    {
        Task<PaginatedList<PartHistoryGroupDto>> GetPaginatedList(PartHistoryFilter filter);
        Task<PartHistoryDto> CreatePartHistory(PartHistoryCreateDto dto);
        Task<PartHistoryDto> UpdatePartHistory(int id, PartHistoryUpdateDto dto);
        Task<PartHistoryDto> GetById(int id);
        Task Delete(int id);
        Task CreateAcceptanceWarehouse(PartAcceptanceDto dto);
        Task CreateStockInWarehouse(PartBatch partBatch, Location? targetLocation = null);
        Task<PartHistoryDto> GetLatestByStkNumberAsync(string stkNumber);
        Task<bool> IsWarehouseStockInAsync(string stkNumber);
        Task ValidateReadyForStockInAsync(string stkNumber);
    }
}
