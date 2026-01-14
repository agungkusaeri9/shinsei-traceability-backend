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
public class MakersController : ControllerBase
{
    private readonly IMakerService _makerService;

    public MakersController(IMakerService makerService)
    {
        _makerService = makerService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] MakerFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _makerService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Makers retrieved successfully");
        }
        var paginated = await _makerService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Makers retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var data = await _makerService.GetByIdAsync(id);
        return ResponseFormatter.Success(data, "Maker retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] MakerCreateDto dto)
    {
        var data = await _makerService.CreateAsync(dto);
        return ResponseFormatter.Success(data, "Maker created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] MakerUpdateDto dto)
    {
        var data = await _makerService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(data, "Maker updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _makerService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Maker deleted successfully");
    }
}
