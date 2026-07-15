using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

// [Authorize]
[Route("api/[controller]")]
[ApiController]
public class StksController : Controller
{
    private readonly IPartBatchService _partBatchService;

    public StksController(IPartBatchService partBatchService)
    {
        _partBatchService = partBatchService;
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