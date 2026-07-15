using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPartHistoryService
    {
        Task<PaginatedList<PartHistoryDto>> GetPaginatedList(PartHistoryFilter filter);
        Task<PartHistoryDto> CreatePartHistory(PartHistoryCreateDto dto);
        Task<PartHistoryDto> UpdatePartHistory(int id, PartHistoryUpdateDto dto);
        Task<PartHistoryDto> GetById(int id);
        Task Delete(int id);
        Task CreateAcceptanceWarehouse(string stkNumber);
        Task CreateStockInWarehouse(string stkNumber);
        Task<PartHistoryDto> GetLatestByStkNumberAsync(string stkNumber);
    }
}
