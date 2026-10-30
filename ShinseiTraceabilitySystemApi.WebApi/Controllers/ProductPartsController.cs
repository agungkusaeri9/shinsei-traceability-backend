using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProductPartsController : ControllerBase
{
    private readonly IProductPartService _productPartService;

    public ProductPartsController(IProductPartService productPartService)
    {
        _productPartService = productPartService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] ProductPartFilter filter)
    {
        var paginated = await _productPartService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "ProductParts retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var data = await _productPartService.GetByIdAsync(id);
        return ResponseFormatter.Success(data, "ProductPart retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] List<ProductPartCreateDto> dto)
    {
        var data = await _productPartService.CreateAsync(dto);
        return ResponseFormatter.Success(data, "ProductPart created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] ProductPartUpdateDto dto)
    {
        var data = await _productPartService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(data, "ProductPart updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _productPartService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "ProductPart deleted successfully");
    }
}
