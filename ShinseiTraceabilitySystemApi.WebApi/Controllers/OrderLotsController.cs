using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class OrderLotsController : ControllerBase
{
    private readonly IOrderLotService _service;

    public OrderLotsController(IOrderLotService service)
    {
        _service = service;
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int limit = 20)
    {
        var data = await _service.SearchAsync(q, page, limit);
        return ResponseFormatter.SuccessWithPagination(data);
    }

    [HttpGet("{lotNumber}")]
    public async Task<IActionResult> GetListProduct(string lotNumber)
    {
        var products = await _service.GetListProductAsync(lotNumber);
        return ResponseFormatter.Success(products);
    }
}
