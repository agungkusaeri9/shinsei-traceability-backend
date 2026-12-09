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
public class MaterialFeedingsController : ControllerBase
{
    private readonly IMaterialFeedingService _service;

    public MaterialFeedingsController(IMaterialFeedingService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] MaterialFeedingFilter filter)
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

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MaterialFeedingCreateDto dto)
    {
        var result = await _service.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Created successfully");
    }

    [HttpPost("ByOrderNumbers")]
    public async Task<IActionResult> CreateByOrderNumbers([FromBody] MaterialFeedingCreateByOrderNumbersDto dto)
    {
        var result = await _service.CreateByOrderNumbersAsync(dto);
        return ResponseFormatter.Success(result, "Created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] MaterialFeedingUpdateDto dto)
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
