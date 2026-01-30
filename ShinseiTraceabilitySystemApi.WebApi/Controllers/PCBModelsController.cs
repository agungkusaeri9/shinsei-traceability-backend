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
    public class PCBModelsController : ControllerBase
    {
        private readonly IPCBModelService _pcbModelService;

        public PCBModelsController(IPCBModelService pcbModelService)
        {
            _pcbModelService = pcbModelService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync([FromQuery] PCBModelFilter filter)
        {
            if (filter.Paginate == false)
            {
                var data = await _pcbModelService.GetAllWithoutPagination(filter);
                return ResponseFormatter.Success(data, "PCB Models retrieved successfully");
            }

            var paginated = await _pcbModelService.GetAllAsync(filter);
            return ResponseFormatter.SuccessWithPagination(paginated, "PCB Models retrieved successfully");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(int id)
        {
            var result = await _pcbModelService.GetByIdAsync(id);
            return ResponseFormatter.Success(result, "PCB Model retrieved successfully");
        }

        [HttpPost]
        public async Task<IActionResult> CreateAsync([FromBody] PCBModelCreateDto dto)
        {
            var result = await _pcbModelService.CreateAsync(dto);
            return ResponseFormatter.Success(result, "PCB Model created successfully");
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAsync(int id, [FromBody] PCBModelUpdateDto dto)
        {
            var result = await _pcbModelService.UpdateAsync(id, dto);
            return ResponseFormatter.Success(result, "PCB Model updated successfully");
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            await _pcbModelService.DeleteAsync(id);
            return ResponseFormatter.Success(null, "PCB Model deleted successfully");
        }
    }
}