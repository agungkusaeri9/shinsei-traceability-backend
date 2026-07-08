using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

// [Authorize]
[Route("api/[controller]")]
[ApiController]
public class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;

    public RolesController(IRoleService roleService)
    {
        _roleService = roleService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] RoleFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _roleService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Role retrieved successfully");
        }

        var paginated = await _roleService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Role retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var result = await _roleService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Role retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] RoleCreateDto dto)
    {
        var result = await _roleService.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Role created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] RoleUpdateDto dto)
    {
        var result = await _roleService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Role updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _roleService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Role deleted successfully");
    }
}
