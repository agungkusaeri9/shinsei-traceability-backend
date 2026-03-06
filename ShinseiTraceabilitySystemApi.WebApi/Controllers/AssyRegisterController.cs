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
    public class AssyRegisterController : ControllerBase
    {
        private readonly IAssyRegisterService _assyRegisterService;

        public AssyRegisterController(IAssyRegisterService assyRegisterService)
        {
            _assyRegisterService = assyRegisterService;
        }

        [HttpGet]
        public async Task<IActionResult> GetPagedAsync([FromQuery] AssyRegisterFilter filter)
        {
            var result = await _assyRegisterService.GetPaginatedAsync(filter);
            return ResponseFormatter.SuccessWithPagination(result, "Assy registers retrieved successfully");
        }

        [HttpPost]
        public async Task<IActionResult> CreateAsync([FromBody] AssyRegisterCreateDto dto)
        {
            var result = await _assyRegisterService.CreateAsync(dto);
            return ResponseFormatter.Success(result, "Assy register created successfully");
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetByIdAsync(int id)
        {
            var result = await _assyRegisterService.GetByIdAsync(id);
            return ResponseFormatter.Success(result, "Assy register retrieved successfully");
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            await _assyRegisterService.DeleteAsync(id);
            return ResponseFormatter.Success(null, "Assy register deleted successfully");
        }

        [HttpGet("detail")]
        public async Task<IActionResult> GetDetailAsync([FromQuery] string smtLotNumber)
        {
            var result = await _assyRegisterService.GetDetailAsync(smtLotNumber);
            return ResponseFormatter.Success(result, "Assy register detail retrieved successfully");
        }
    }
}