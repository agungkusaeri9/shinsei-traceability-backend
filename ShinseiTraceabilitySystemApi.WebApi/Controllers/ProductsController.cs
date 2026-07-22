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
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] ProductFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _productService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Products retrieved successfully");
        }
        var paginated = await _productService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Products retrieved successfully");
    }

    // [HttpGet("product-stks")]
    // public async Task<IActionResult> GetProductStksAsync([FromQuery] ProductFilter filter)
    // {
    //     var paginated = await _productService.GetProductStksAsync(filter);
    //     return ResponseFormatter.SuccessWithPagination(paginated, "Product STKs retrieved successfully");
    // }

    [HttpGet("product-stks/{id}")]
    public async Task<IActionResult> GetProductStkByIdAsync(int id)
    {
        var data = await _productService.GetProductStkByIdAsync(id);
        return ResponseFormatter.Success(data, "Product STK retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var data = await _productService.GetByIdAsync(id);
        return ResponseFormatter.Success(data, "Product retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] ProductCreateDto dto)
    {
        var data = await _productService.CreateAsync(dto);
        return ResponseFormatter.Success(data, "Product created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] ProductUpdateDto dto)
    {
        var data = await _productService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(data, "Product updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _productService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Product deleted successfully");
    }
}
