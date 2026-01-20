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
public class SubRacksController : ControllerBase
{
    private readonly ISubRackService _subRackService;

    public SubRacksController(ISubRackService subRackService)
    {
        _subRackService = subRackService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] SubRackFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _subRackService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "SubRacks retrieved successfully");
        }

        var paginated = await _subRackService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "SubRacks retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var result = await _subRackService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "SubRack retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] SubRackCreateDto dto)
    {
        var result = await _subRackService.CreateAsync(dto);
        return ResponseFormatter.Success(result, "SubRack created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] SubRackUpdateDto dto)
    {
        var result = await _subRackService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "SubRack updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _subRackService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "SubRack deleted successfully");
    }
}
