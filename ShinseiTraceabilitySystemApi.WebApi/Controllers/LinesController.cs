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
public class LinesController : ControllerBase
{
    private readonly ILineService _lineService;
    public LinesController(ILineService lineService)
    {
        _lineService = lineService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] LineFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _lineService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Line retrieved successfully");
        }

        var paginated = await _lineService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Line retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] LineCreateDto dto)
    {
        var result = await _lineService.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Line created successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var result = await _lineService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Line retrieved successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] LineUpdateDto dto)
    {
        var result = await _lineService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Line updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _lineService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Line deleted successfully");
    }
}

