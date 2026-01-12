using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class RacksController : ControllerBase
{
    private readonly IRackService _rackService;
    public RacksController(IRackService rackService)
    {
        _rackService = rackService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] RackFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _rackService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Rack retrieved successfully");
        }

        var paginated = await _rackService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Rack retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] RackCreateDto dto)
    {
        var result = await _rackService.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Rack created successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var result = await _rackService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Rack retrieved successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] RackUpdateDto dto)
    {
        var result = await _rackService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Rack updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _rackService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Rack deleted successfully");
    }
}
