using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class PrintController : ControllerBase
{
    private readonly IPrinterService _printerService;
    private readonly IPrintLogService _printLogService;

    public PrintController(IPrinterService printerService, IPrintLogService printLogService)
    {
        _printerService = printerService;
        _printLogService = printLogService;
    }

    [HttpGet]
    public async Task<IActionResult> GetLogs([FromQuery] PrintLogFilter filter, CancellationToken cancellationToken)
    {
        if (filter.Paginate == false)
        {
            var data = await _printLogService.GetLogsWithoutPaginationAsync(filter, cancellationToken);
            return ResponseFormatter.Success(data, "Print logs retrieved successfully");
        }

        var result = await _printLogService.GetLogsAsync(filter, cancellationToken);
        return ResponseFormatter.SuccessWithPagination(result, "Print logs retrieved successfully");
    }

    [HttpPost("{id}/reprint")]
    public async Task<IActionResult> Reprint(string id, CancellationToken cancellationToken = default)
    {
        var result = await _printerService.ReprintAsync(id, cancellationToken);
        return ResponseFormatter.Success(result, "Reprint succeeded");
    }
}
