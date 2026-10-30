using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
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
    public class PartHistoryController : ControllerBase
    {
        private readonly IPartHistoryService _service;

        public PartHistoryController(IPartHistoryService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> CreatePartHistory([FromBody] PartHistoryCreateDto dto)
        {
            var result = await _service.CreatePartHistory(dto);
            return ResponseFormatter.Success(result, "Part history created successfully");
        }

        [HttpGet]
        public async Task<IActionResult> GetPartHistory([FromQuery] PartHistoryFilter filter)
        {
            var result = await _service.GetPaginatedList(filter);
            return ResponseFormatter.SuccessWithPagination(result, "Part history obtained successfully");
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetPartHistoryById(int id)
        {
            var result = await _service.GetById(id);
            return ResponseFormatter.Success(result, "Part history obtained successfully");
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeletePartHistory(int id)
        {
            await _service.Delete(id);
            return ResponseFormatter.Success("Success", "Part history deleted successfully");
        }
    }
}
