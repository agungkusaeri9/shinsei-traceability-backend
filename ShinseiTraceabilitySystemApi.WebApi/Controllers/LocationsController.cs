using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

// [Authorize]
[Route("api/[controller]")]
[ApiController]
public class LocationsController : ControllerBase
{
    private readonly ILocationService _locationService;
    
    public LocationsController(ILocationService locationService)
    {
        _locationService = locationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync([FromQuery] BaseFilter filter)
    {
        var paginated = await _locationService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Locations retrieved successfully");
    }

    [HttpGet("Flat")]
    public async Task<IActionResult> GetFlatLocationsAsync([FromQuery] BaseFilter filter)
    {
        var paginated = await _locationService.GetFlatLocationsAsync(filter);
        return ResponseFormatter.SuccessWithPagination(paginated, "Flat locations retrieved successfully");
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var result = await _locationService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Location retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] ShinseiTraceabilitySystemApi.Application.Dtos.LocationCreateDto dto)
    {
        var result = await _locationService.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Location created successfully");
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] ShinseiTraceabilitySystemApi.Application.Dtos.LocationUpdateDto dto)
    {
        var result = await _locationService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Location updated successfully");
    }


    [HttpGet("check-stk")]
    public async Task<IActionResult> CheckLocationByStkAsync([FromQuery] ShinseiTraceabilitySystemApi.Application.Dtos.LocationCheckStkRequestDto dto)
    {
        var result = await _locationService.CheckLocationByStkAsync(dto.Stk, dto.Shelf, dto.Bin, dto.Rack);
        if (!result.IsValid)
        {
            return StatusCode(StatusCodes.Status400BadRequest, new ShinseiTraceabilitySystemApi.Application.Common.ApiResponse<ShinseiTraceabilitySystemApi.Application.Dtos.LocationCheckStkDto>(false, result.Message, result.Data));
        }
        return ResponseFormatter.Success(result.Data, result.Message);
    }

    [HttpPost("check-stk")]
    public async Task<IActionResult> CheckLocationByStkPostAsync([FromBody] ShinseiTraceabilitySystemApi.Application.Dtos.LocationCheckStkRequestDto dto)
    {
        var result = await _locationService.CheckLocationByStkAsync(dto.Stk, dto.Shelf, dto.Bin, dto.Rack);
        if (!result.IsValid)
        {
            return StatusCode(StatusCodes.Status400BadRequest, new ShinseiTraceabilitySystemApi.Application.Common.ApiResponse<ShinseiTraceabilitySystemApi.Application.Dtos.LocationCheckStkDto>(false, result.Message, result.Data));
        }
        return ResponseFormatter.Success(result.Data, result.Message);
    }

    [AllowAnonymous]
    [HttpGet("ExportQr")]
    public async Task<IActionResult> ExportQrAsync([FromQuery] ShinseiTraceabilitySystemApi.Application.Dtos.LocationQrFilterDto filter)
    {
        var pdfBytes = await _locationService.GenerateLocationQrPdfAsync(filter);
        return File(pdfBytes, "application/pdf", "LocationQRs.pdf");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        await _locationService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Location deleted successfully");
    }
}
