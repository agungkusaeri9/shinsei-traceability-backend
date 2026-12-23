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

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 20,
        [FromQuery] string? search = null)
    {
        var data = await _service.GetAllAsync(page, limit, search);
        return ResponseFormatter.SuccessWithPagination(data);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int limit = 20)
    {
        var data = await _service.SearchAsync(q, page, limit);
        return ResponseFormatter.SuccessWithPagination(data);
    }

    [HttpGet("{lotNumber}/stk-history")]
    public async Task<IActionResult> GetStkHistory(string lotNumber, [FromQuery] int productId)
    {
        var histories = await _service.GetStkHistoryAsync(lotNumber, productId);
        return ResponseFormatter.Success(histories);
    }

    [HttpGet("{lotNumber}/products/grouped-by-code")]
    public async Task<IActionResult> GetProductsGroupedByCode(string lotNumber)
    {
        var groups = await _service.GetProductsGroupedByCodeAsync(lotNumber);
        return ResponseFormatter.Success(groups);
    }

    [HttpGet("{lotNumber}")]
    public async Task<IActionResult> GetListProduct(string lotNumber)
    {
        var products = await _service.GetListProductAsync(lotNumber);
        return ResponseFormatter.Success(products);
    }
}
