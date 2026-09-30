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
public class BoxesController : ControllerBase
{
    private readonly IBoxService _service;

    public BoxesController(IBoxService service)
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

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Retrieved successfully");
    }

    [HttpGet("by-po")]
    public async Task<IActionResult> GetByPONumber([FromQuery] string poNumber)
    {
        var result = await _service.GetByPONumberAsync(poNumber);
        return ResponseFormatter.Success(result, "Retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BoxCreateDto dto)
    {
        var result = await _service.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] BoxUpdateDto dto)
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