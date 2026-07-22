using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers 
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SmtPartRegisterController : ControllerBase
    {
        private readonly ISmtPartRegisterService _smtPartRegisterService;

        public SmtPartRegisterController(ISmtPartRegisterService smtPartRegisterService)
        {
            _smtPartRegisterService = smtPartRegisterService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PaginatedList<SmtPartRegisterDto>), 200)]
        public async Task<IActionResult> GetPagedAsync (
            [FromQuery] SmtPartRegisterFilter filter
        )
        {
            var result = await _smtPartRegisterService.GetPaginatedAsync(filter);

            return ResponseFormatter.SuccessWithPagination(result, "Smt Part Registers retrieved successfully");
        }

        [HttpPost]
        [ProducesResponseType(typeof(SmtPartRegisterDto), 201)]
        public async Task<IActionResult> CreateAsync (
            [FromBody] SmtPartRegisterCreateDto dto
        )
        {
            var result = await _smtPartRegisterService.CreateAsync(dto);

            return ResponseFormatter.Success(result, "Smt Part Register created successfully");
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(SmtPartRegisterDto), 200)]
        public async Task<IActionResult> GetByIdAsync (int id)
        {
            var result = await _smtPartRegisterService.GetByIdAsync(id);

            return ResponseFormatter.Success(result, "Smt Part Register retrieved successfully");
        }

        [HttpPatch("{id:int}")]
        [ProducesResponseType(typeof(SmtPartRegisterDto), 200)]
        public async Task<IActionResult> UpdateAsync (
            int id, 
            [FromBody] SmtPartRegisterUpdateDto dto
        )
        {
            var result = await _smtPartRegisterService.UpdateAsync(id, dto);

            return ResponseFormatter.Success(result, "Smt Part Register updated successfully");
        }
    }
}