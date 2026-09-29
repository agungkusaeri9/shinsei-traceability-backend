using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class AssyController : ControllerBase
{
    private readonly IAssyService _service;

    public AssyController(IAssyService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AssyCreateDto dto)
    {
        var result = await _service.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Created successfully");
    }

    [HttpPost("Finish")]
    public async Task<IActionResult> Finish([FromBody] AssyBoxCreateDto dto)
    {
        var result = await _service.FinishAsync(dto);
        return ResponseFormatter.Success(result, "Finished successfully");
    }

    [HttpPost("Delivered")]
    public async Task<IActionResult> Delivered([FromBody] AssyBoxDelivered dto)
    {
        var result = await _service.CreateDeliveredAsync(dto);
        return ResponseFormatter.Success(result, "Delivered successfully");
    }
}