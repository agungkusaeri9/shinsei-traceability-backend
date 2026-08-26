using System.Threading.Tasks;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IWarehouseDashboardService
{
    Task<WarehouseDashboardDto> GetWarehouseDashboardDataAsync();
    Task<PaginatedList<PartWithoutRackDto>> GetPartsWithoutRackPaginatedAsync(BaseFilter filter);
    Task<PaginatedList<RecentAcceptanceLogDto>> GetRecentAcceptancesPaginatedAsync(BaseFilter filter);
}
