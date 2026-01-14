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
public class ModelsController : ControllerBase
{
    private readonly IModelService _modelService;

    public ModelsController(IModelService modelService)
    {
        _modelService = modelService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] ModelFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _modelService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Models retrieved successfully");
        }
        var paginated = await _modelService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Models retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var data = await _modelService.GetByIdAsync(id);
        return ResponseFormatter.Success(data, "Model retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] ModelCreateDto dto)
    {
        var data = await _modelService.CreateAsync(dto);
        return ResponseFormatter.Success(data, "Model created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] ModelUpdateDto dto)
    {
        var data = await _modelService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(data, "Model updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _modelService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Model deleted successfully");
    }
}
