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
public class MachinesController : ControllerBase
{
    private readonly IMachineService _machineService;

    public MachinesController(IMachineService machineService)
    {
        _machineService = machineService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] MachineFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _machineService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Machines retrieved successfully");
        }
        var paginated = await _machineService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Machines retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var data = await _machineService.GetByIdAsync(id);
        return ResponseFormatter.Success(data, "Machine retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] MachineCreateDto dto)
    {
        var data = await _machineService.CreateAsync(dto);
        return ResponseFormatter.Success(data, "Machine created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] MachineUpdateDto dto)
    {
        var data = await _machineService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(data, "Machine updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _machineService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Machine deleted successfully");
    }
}
