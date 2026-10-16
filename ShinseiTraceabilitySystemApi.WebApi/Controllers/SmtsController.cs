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
    public class SmtsController : ControllerBase
    {
        private readonly ISmtService _smtService;

        public SmtsController(ISmtService smtService)
        {
            _smtService = smtService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] SmtFilter filter)
        {
            var result = await _smtService.GetByAsync(filter);
            return ResponseFormatter.SuccessWithPagination(result, "Retrieved successfully");
        }

        [HttpPost]
        [ProducesResponseType(typeof(List<SmtResponseDto>), 201)]
        public async Task<IActionResult> Create([FromBody] SmtRegisterDto dto)
        {
            var result = await _smtService.CreateAsync(dto);
            return ResponseFormatter.Success(result, "SMT created successfully", 201);
        }

        [HttpPost("acceptance")]
        [ProducesResponseType(typeof(PartHistoryDto), 201)]
        public async Task<IActionResult> Acceptance([FromBody] SmtAcceptanceDto dto)
        {
            var result = await _smtService.AcceptanceAsync(dto);
            return ResponseFormatter.Success(result, "SMT acceptance recorded successfully", 201);
        }

        [HttpPost("finish")]
        [ProducesResponseType(typeof(List<SmtResponseDto>), 200)]
        public async Task<IActionResult> Finish([FromBody] SmtFinishDto dto)
        {
            var result = await _smtService.FinishAsync(dto);
            return ResponseFormatter.Success(result, "SMT finish recorded successfully");
        }
    }
}
