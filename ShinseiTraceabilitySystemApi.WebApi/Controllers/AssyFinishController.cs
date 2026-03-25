using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AssyFinishController
    {
        private readonly IAssyFinishService _assyFinishService;

        public AssyFinishController(IAssyFinishService assyFinishService)
        {
            _assyFinishService = assyFinishService;
        }

        [HttpGet]
        public async Task<IActionResult> GetPagedAsync([FromQuery] AssyFinishFilter filter)
        {
            var result = await _assyFinishService.GetPaginatedAsync(filter);
            return ResponseFormatter.SuccessWithPagination(result, "Assy registers retrieved successfully");
        }

        [HttpPost]
        public async Task<IActionResult> CreateAsync([FromBody] AssyFinishCreateDto dto)
        {
            var result = await _assyFinishService.CreateAsync(dto);
            return ResponseFormatter.Success(result, "Assy register created successfully");
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetByIdAsync(int id)
        {
            var result = await _assyFinishService.GetByIdAsync(id);
            return ResponseFormatter.Success(result, "Assy register retrieved successfully");
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            await _assyFinishService.DeleteAsync(id);
            return ResponseFormatter.Success(null, "Assy register deleted successfully");
        }

        [HttpGet("detail")]
        public async Task<IActionResult> GetDetailAsync([FromQuery] string smtLotNumber)
        {
            var result = await _assyFinishService.GetDetailAsync(smtLotNumber);
            return ResponseFormatter.Success(result, "Assy register detail retrieved successfully");
        }
    }
}