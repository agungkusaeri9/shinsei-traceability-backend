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
public class AreasController : ControllerBase
{
    private readonly IAreaService _areaService;

    public AreasController(IAreaService areaService)
    {
        _areaService = areaService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] AreaFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _areaService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Area retrieved successfully");
        }

        var result = await _areaService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(result, "Area retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _areaService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Area retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AreaCreateDto dto)
    {
        var result = await _areaService.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Area created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] AreaUpdateDto dto)
    {
        var result = await _areaService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Area updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _areaService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Area deleted successfully");
    }
}
