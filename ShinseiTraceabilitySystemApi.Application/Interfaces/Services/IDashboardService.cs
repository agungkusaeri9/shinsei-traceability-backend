using System.Threading.Tasks;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IDashboardService
{
    Task<StkTrackingSummaryDto> GetTrackingSummaryAsync();
    Task<List<StkTrackingItemDto>> GetStkTrackingTableAsync();
    Task<PaginatedList<StkTrackingItemDto>> GetStkTrackingTablePaginatedAsync(StkTrackingTableFilter filter);
    Task<WarehouseDashboardDto> GetWarehouseDashboardDataAsync();
    Task<List<AreaStkSummaryDto>> GetStkByAreaAsync();
    Task<PaginatedList<PartWithoutRackDto>> GetPartsWithoutRackPaginatedAsync(BaseFilter filter);
    Task<PaginatedList<RecentAcceptanceLogDto>> GetRecentAcceptancesPaginatedAsync(BaseFilter filter);
}
