using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class OrderPOsController : ControllerBase
{
    private readonly IOrderPOService _service;

    public OrderPOsController(IOrderPOService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] BaseFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _service.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Retrieved successfully");
        }
        var result = await _service.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(result, "Retrieved successfully");
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int limit = 20)
    {
        var result = await _service.SearchAsync(q, page, limit);
        return ResponseFormatter.SuccessWithPagination(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] OrderPOCreateDto dto)
    {
        var result = await _service.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Created successfully", 201);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] OrderPOUpdateDto dto)
    {
        var result = await _service.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Deleted successfully");
    }
}
