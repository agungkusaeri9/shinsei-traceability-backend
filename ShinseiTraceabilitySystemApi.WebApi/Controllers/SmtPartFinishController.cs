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
    public class SmtPartFinishController : ControllerBase
    {
        private readonly ISmtFinishService _service;

        public SmtPartFinishController(ISmtFinishService service)
        {
            _service = service;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PaginatedList<SmtPartFinishDto>), 200)]
        public async Task<IActionResult> GetAll(
            [FromQuery] SmtPartFinishFilter filter
        )
        {
            var result = await _service.GetPaginatedAsync(filter);

            return ResponseFormatter.SuccessWithPagination(result, "Smt part finish retrieved successfully");
        }

        [HttpPost]
        [ProducesResponseType(typeof(SmtPartFinishDto), 201)]
        public async Task<IActionResult> Create(
            SmtPartFinishCreateDto dto
        )
        {
            var result = await _service.CreateAsync(dto);

            return ResponseFormatter.Success(result, "Smt part finish created successfully");
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(SmtPartFinishDto), 200)]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);

            return ResponseFormatter.Success(result, "Smt part finish retrieved successfully");
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(200)]
        public async Task<IActionResult> Delete(int id) 
        {
            await _service.DeleteAsync(id);
            return ResponseFormatter.Success(null, "Smt part finish deleted successfully");
        }
    }
}