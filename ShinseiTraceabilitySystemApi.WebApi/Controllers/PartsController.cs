using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers
{
    // [Authorize]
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
            if (filter.Paginate == false)
            {
                var data = await _partService.GetAllWithoutPagination(filter);
                return ResponseFormatter.Success(data, "Parts retrieved successfully");
            }

            var paginated = await _partService.GetAllAsync(filter);
            return ResponseFormatter.SuccessWithPagination(paginated, "Parts retrieved successfully");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(int id)
        {
            var result = await _partService.GetByIdAsync(id);
            return ResponseFormatter.Success(result, "Part retrieved successfully");
        }

        [HttpGet("Code/{code}")]
        public async Task<IActionResult> GetByCodeAsync(string code)
        {
            var result = await _partService.GetByCodeAsync(code);
            return ResponseFormatter.Success(result, "Part retrieved successfully");
        }





        [HttpPost("GenerateSTK")]
        public async Task<IActionResult> GenerateSTKAsync([FromBody] PartGenerateSTKDto dto)
        {
            var stkNumber = await _partService.GenerateSTKAsync(dto.PartCode);
            return ResponseFormatter.Success(new { StkNumber = stkNumber }, "STK generated successfully");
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

        [HttpPost("AssignLocations")]
        public async Task<IActionResult> AssignLocationsAsync([FromBody] PartAssignLocationRequestDto request)
        {
            await _partService.AssignLocationsAsync(request.PartId, request);
            return ResponseFormatter.Success(null, "Locations assigned successfully");
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            await _partService.DeleteAsync(id);
            return ResponseFormatter.Success(null, "Part deleted successfully");
        }

        [HttpPost("ImportLocationMaster")]
        public async Task<IActionResult> ImportLocationMasterAsync([FromForm] PartImportLocationMasterDto dto)
        {
            await _partService.ImportLocationMasterAsync(dto.File, dto.SheetNames);
            return ResponseFormatter.Success(null, "Location master and Part locations imported successfully");
        }
    }
}
