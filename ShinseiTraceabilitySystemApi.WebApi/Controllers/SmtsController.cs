using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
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

        [HttpPost]
        [ProducesResponseType(typeof(SmtResponseDto), 201)]
        public async Task<IActionResult> Create([FromBody] SmtRegisterDto dto)
        {
            var result = await _smtService.CreateAsync(dto);
            return ResponseFormatter.Success(result, "SMT created successfully", 201);
        }
    }
}
