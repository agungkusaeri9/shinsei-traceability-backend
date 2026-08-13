using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[ApiController]
[Route("api/wh-stock-ins")]
public class WhStockInController : ControllerBase
{
    private readonly IWhStockInService _whStockInService;

    public WhStockInController(IWhStockInService whStockInService)
    {
        _whStockInService = whStockInService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] WhStockInFilter filter)
    {
        var paginated = await _whStockInService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Stock In WH retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromForm] WhStockInCreateDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _whStockInService.CreateAsync(
            dto, cancellationToken  );

        return ResponseFormatter.Success(result, "Stock In WH created successfully");
    }
}
