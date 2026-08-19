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
    public class PartBatchesController : ControllerBase
    {
        private readonly IPartBatchService _partBatchService;

        public PartBatchesController(IPartBatchService partBatchService)
        {
            _partBatchService = partBatchService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync([FromQuery] PartBatchFilter filter)
        {
            if (filter.Paginate == false)
            {
                var data = await _partBatchService.GetAllWithoutPagination(filter);
                return ResponseFormatter.Success(data, "Part Batches retrieved successfully");
            }

            var paginated = await _partBatchService.GetAllAsync(filter);
            return ResponseFormatter.SuccessWithPagination(paginated, "Part Batches retrieved successfully");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(int id)
        {
            var result = await _partBatchService.GetByIdAsync(id);
            return ResponseFormatter.Success(result, "Part Batch retrieved successfully");
        }

        [HttpGet("allocation-preview")]
        public async Task<IActionResult> GetAllocationPreviewAsync([FromQuery] int productId, [FromQuery] int quantity)
        {
            var result = await _partBatchService.GetAllPartBatchesByProductLotQuantity(productId, quantity);
            return ResponseFormatter.Success(result, "Part Batches retrieved successfully");
        }

        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableByPartIdAsync([FromQuery] int partId)
        {
            var result = await _partBatchService.GetAvailableByPartIdAsync(partId);
            return ResponseFormatter.Success(result, "Available Part Batches retrieved successfully");
        }

        [HttpGet("available-for-order")]
        public async Task<IActionResult> GetAvailableForOrderByPartIdAsync([FromQuery] int partId)
        {
            var result = await _partBatchService.GetAvailableForOrderByPartIdAsync(partId);
            return ResponseFormatter.Success(result, "Available Part Batches for Order retrieved successfully");
        }

        // [HttpPost]
        // public async Task<IActionResult> CreateAsync([FromBody] PartBatchCreateDto dto)
        // {
        //     var result = await _partBatchService.CreateAsync(dto);
        //     return ResponseFormatter.Success(result, "Part Batch created successfully");
        // }

        // [HttpPut("{id}")]
        // public async Task<IActionResult> UpdateAsync(int id, [FromBody] PartBatchUpdateDto dto)
        // {
        //     var result = await _partBatchService.UpdateAsync(id, dto);
        //     return ResponseFormatter.Success(result, "Part Batch updated successfully");
        // }

        // [HttpDelete("{id}")]
        // public async Task<IActionResult> DeleteAsync(int id)
        // {
        //     await _partBatchService.DeleteAsync(id);
        //     return ResponseFormatter.Success(null, "Part Batch deleted successfully");
        // }
    }
}
