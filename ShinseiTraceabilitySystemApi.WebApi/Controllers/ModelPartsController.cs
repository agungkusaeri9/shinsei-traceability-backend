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
    public class ModelPartsController : ControllerBase
    {
        private readonly IModelPartService _modelPartService;

        public ModelPartsController(IModelPartService modelPartService)
        {
            _modelPartService = modelPartService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync([FromQuery] ModelPartFilter filter)
        {
            if (filter.Paginate == false)
            {
                var data = await _modelPartService.GetAllWithoutPagination(filter);
                return ResponseFormatter.Success(data, "ModelParts retrieved successfully");
            }
            var paginated = await _modelPartService.GetAllAsync(filter);
            return ResponseFormatter.SuccessWithPagination(paginated, "ModelParts retrieved successfully");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(int id)
        {
            var result = await _modelPartService.GetByIdAsync(id);
            return ResponseFormatter.Success(result, "ModelPart retrieved successfully");
        }

        [HttpPost]
        public async Task<IActionResult> CreateAsync([FromBody] ModelPartCreateDto dto)
        {
            var result = await _modelPartService.CreateAsync(dto);
            return ResponseFormatter.Success(result, "ModelPart created successfully", 201);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAsync(int id, [FromBody] ModelPartUpdateDto dto)
        {
            var result = await _modelPartService.UpdateAsync(id, dto);
            return ResponseFormatter.Success(result, "ModelPart updated successfully");
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            await _modelPartService.DeleteAsync(id);
            return ResponseFormatter.Success(null, "ModelPart deleted successfully");
        }
    }
}
