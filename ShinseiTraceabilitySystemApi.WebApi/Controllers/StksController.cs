using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class StksController : Controller
{
    private readonly IPartBatchService _partBatchService;

    public StksController(IPartBatchService partBatchService)
    {
        _partBatchService = partBatchService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] PartBatchFilter filter)
    {
        //    if (filter.Paginate == false)
        //    {
        //        var data = await _partBatchService.GetAllWithoutPagination(filter);
        //        return ResponseFormatter.Success(data, "Products retrieved successfully");
        //    }
        var paginated = await _partBatchService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Products retrieved successfully");
    }


    [AllowAnonymous]
    [HttpGet("timelines")]
    [HttpGet("stk-timelines")]
    public async Task<IActionResult> GetStkTimelinesAsync([FromQuery] StkTrackingTableFilter filter)
    {
        var paginated = await _partBatchService.GetStkTimelinesPaginatedAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "STK timelines retrieved successfully");
    }

    [AllowAnonymous]
    [HttpGet("timelines/{stkNumber}")]
    public async Task<IActionResult> GetStkTimelineByStkNumberAsync(string stkNumber)
    {
        var data = await _partBatchService.GetStkTimelineByStkNumberAsync(stkNumber);
        if (data == null)
            return ResponseFormatter.Error($"STK timeline for '{stkNumber}' not found.");
        return ResponseFormatter.Success(data, "STK timeline retrieved successfully");
    }

    [AllowAnonymous]
    [HttpGet("{stkNumber}")]
    public async Task<IActionResult> GetByStkNumberAsync(string stkNumber)
    {
        var data = await _partBatchService.GetByStkNumberAsync(stkNumber);
        return ResponseFormatter.Success(data, "STK retrieved successfully.");
    }

    [HttpPost("wh-acceptance/{stkNumber}")]
    public async Task<IActionResult> GetByWhAcceptanceByStkNumberAsync(string stkNumber)
    {
        var result = await _partBatchService.IsWhAcceptanceByStkNumberAsync(stkNumber);
        return ResponseFormatter.Success(
            result,
            "Warehouse acceptance validation completed successfully.");
    }
}