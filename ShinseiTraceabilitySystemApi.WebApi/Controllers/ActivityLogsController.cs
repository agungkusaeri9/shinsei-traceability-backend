using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[Route("api/activity-logs")]
[ApiController]
public class ActivityLogsController : ControllerBase
{
    private readonly IActivityLogService _activityLogService;

    public ActivityLogsController(IActivityLogService activityLogService)
    {
        _activityLogService = activityLogService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ActivityLogFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _activityLogService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Activity logs retrieved successfully");
        }

        var result = await _activityLogService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(result, "Activity logs retrieved successfully");
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _activityLogService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Activity log detail retrieved successfully");
    }
}
