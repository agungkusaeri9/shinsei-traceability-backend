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
    public class PartAcceptancesController : ControllerBase
    {
        private readonly IPartAcceptanceService _partAcceptanceService;

        public PartAcceptancesController(IPartAcceptanceService partAcceptanceService)
        {
            _partAcceptanceService = partAcceptanceService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync([FromQuery] PartAcceptanceFilter filter)
        {
            if (filter.Paginate == false)
            {
                var data = await _partAcceptanceService.GetAllWithoutPagination(filter);
                return ResponseFormatter.Success(data, "Part Acceptances retrieved successfully");
            }

            var paginated = await _partAcceptanceService.GetAllAsync(filter);
            return ResponseFormatter.SuccessWithPagination(paginated, "Part Acceptances retrieved successfully");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(int id)
        {
            var result = await _partAcceptanceService.GetByIdAsync(id);
            return ResponseFormatter.Success(result, "Part Acceptance retrieved successfully");
        }


        [HttpGet("get-by-stk/{stkNumber}")]
        public async Task<IActionResult> GetByStkNumberAsync(string stkNumber)
        {
            var result = await _partAcceptanceService.GetByStkNumberAsync(stkNumber);
            return ResponseFormatter.Success(result, "Part Acceptance retrieved successfully");
        }

        [HttpPost]
        public async Task<IActionResult> CreateAsync([FromBody] PartAcceptanceCreateDto dto)
        {
            var result = await _partAcceptanceService.CreateAsync(dto);
            return ResponseFormatter.Success(result, "Part Acceptance created successfully");
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAsync(int id, [FromBody] PartAcceptanceUpdateDto dto)
        {
            var result = await _partAcceptanceService.UpdateAsync(id, dto);
            return ResponseFormatter.Success(result, "Part Acceptance updated successfully");
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            await _partAcceptanceService.DeleteAsync(id);
            return ResponseFormatter.Success(null, "Part Acceptance deleted successfully");
        }
    }
}
