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
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;
    public CustomersController(ICustomerService providerService)
    {
        _customerService = providerService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] CustomerFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _customerService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Customer retrieved successfully");
        }

        var paginated = await _customerService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Customer retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CustomerCreateDto dto)
    {
        var result = await _customerService.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Customer created successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var result = await _customerService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Customer retrieved successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] CustomerUpdateDto dto)
    {
        var result = await _customerService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Customer updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _customerService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Customer deleted successfully");
    }
}
