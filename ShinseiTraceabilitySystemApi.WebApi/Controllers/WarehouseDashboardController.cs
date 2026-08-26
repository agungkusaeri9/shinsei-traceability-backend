using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class WarehouseDashboardController : ControllerBase
{
    private readonly IWarehouseDashboardService _warehouseDashboardService;

    public WarehouseDashboardController(IWarehouseDashboardService warehouseDashboardService)
    {
        _warehouseDashboardService = warehouseDashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> GetWarehouseDashboardDataAsync()
    {
        var data = await _warehouseDashboardService.GetWarehouseDashboardDataAsync();
        return ResponseFormatter.Success(data, "Warehouse dashboard data retrieved successfully");
    }

    [HttpGet("parts-without-rack")]
    public async Task<IActionResult> GetPartsWithoutRackAsync([FromQuery] ShinseiTraceabilitySystemApi.Application.Filters.BaseFilter filter)
    {
        var data = await _warehouseDashboardService.GetPartsWithoutRackPaginatedAsync(filter);
        return ResponseFormatter.SuccessWithPagination(data, "Parts without rack retrieved successfully");
    }

    [HttpGet("recent-acceptances")]
    public async Task<IActionResult> GetRecentAcceptancesAsync([FromQuery] ShinseiTraceabilitySystemApi.Application.Filters.BaseFilter filter)
    {
        var data = await _warehouseDashboardService.GetRecentAcceptancesPaginatedAsync(filter);
        return ResponseFormatter.SuccessWithPagination(data, "Recent acceptances retrieved successfully");
    }
}
