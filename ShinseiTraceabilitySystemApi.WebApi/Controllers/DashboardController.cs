using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("tracking-summary")]
    public async Task<IActionResult> GetTrackingSummaryAsync()
    {
        var result = await _dashboardService.GetTrackingSummaryAsync();
        return ResponseFormatter.Success(result, "Dashboard STK tracking summary retrieved successfully");
    }

    [HttpGet("stk-tracking-table")]
    public async Task<IActionResult> GetStkTrackingTableAsync([FromQuery] StkTrackingTableFilter filter)
    {
        var data = await _dashboardService.GetStkTrackingTablePaginatedAsync(filter);
        return ResponseFormatter.SuccessWithPagination(data, "Dashboard STK tracking table data retrieved successfully");
    }

    [HttpGet("warehouse-summary")]
    public async Task<IActionResult> GetWarehouseSummaryAsync()
    {
        var dashboardData = await _dashboardService.GetWarehouseDashboardDataAsync();
        var summary = new
        {
            dashboardData.TotalPartAcceptanceReady,
            dashboardData.TotalPartAcceptanceReadyQuantity,
            dashboardData.TotalPartStockIn,
            dashboardData.TotalPartStockInQuantity,
            dashboardData.TotalMaterialFeeding,
            dashboardData.TotalMaterialFeedingQuantity,
            dashboardData.TotalPartsInWarehouse,
            dashboardData.TotalPartQuantity
        };
        return ResponseFormatter.Success(summary, "Dashboard warehouse summary retrieved successfully");
    }

    [HttpGet("stk-by-area")]
    public async Task<IActionResult> GetStkByAreaAsync()
    {
        var dashboardData = await _dashboardService.GetWarehouseDashboardDataAsync();
        return ResponseFormatter.Success(dashboardData.StkByArea, "Total STK based on Area retrieved successfully");
    }

    [HttpGet("acceptance-trend")]
    public async Task<IActionResult> GetInboundTrendAsync()
    {
        var dashboardData = await _dashboardService.GetWarehouseDashboardDataAsync();
        return ResponseFormatter.Success(dashboardData.InboundTrend, "Inbound Part Acceptance Trend retrieved successfully");
    }

    [HttpGet("parts-without-rack")]
    public async Task<IActionResult> GetPartsWithoutRackAsync([FromQuery] BaseFilter filter)
    {
        var data = await _dashboardService.GetPartsWithoutRackPaginatedAsync(filter);
        return ResponseFormatter.SuccessWithPagination(data, "Parts without rack retrieved successfully");
    }

    [HttpGet("recent-acceptances")]
    public async Task<IActionResult> GetRecentAcceptancesAsync([FromQuery] BaseFilter filter)
    {
        var data = await _dashboardService.GetRecentAcceptancesPaginatedAsync(filter);
        return ResponseFormatter.SuccessWithPagination(data, "Recent acceptances retrieved successfully");
    }
}
