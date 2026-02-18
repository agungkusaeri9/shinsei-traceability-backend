using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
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
    }
}
