using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PartsController : ControllerBase
    {
        private readonly IPartService _partService;

        public PartsController(IPartService partService)
        {
            _partService = partService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync([FromQuery] PartFilter filter)
        {
            var result = await _partService.GetAllAsync(filter);
            return ResponseFormatter.Success(result, "Parts retrieved successfully");
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllWithoutPagination([FromQuery] PartFilter filter)
        {
            var result = await _partService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(result, "Parts retrieved successfully");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(int id)
        {
            var result = await _partService.GetByIdAsync(id);
            if (result == null) return ResponseFormatter.Error("Part not found", 404);
            return ResponseFormatter.Success(result, "Part retrieved successfully");
        }

        [HttpPost]
        public async Task<IActionResult> CreateAsync([FromBody] PartCreateDto dto)
        {
            var result = await _partService.CreateAsync(dto);
            return ResponseFormatter.Success(result, "Part created successfully");
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAsync(int id, [FromBody] PartUpdateDto dto)
        {
            var result = await _partService.UpdateAsync(id, dto);
            return ResponseFormatter.Success(result, "Part updated successfully");
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            var result = await _partService.DeleteAsync(id);
            if (!result) return ResponseFormatter.Error("Part not found", 404);
            return ResponseFormatter.Success(true, "Part deleted successfully");
        }
    }
}
