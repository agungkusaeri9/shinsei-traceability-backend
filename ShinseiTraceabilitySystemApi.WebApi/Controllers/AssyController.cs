using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class AssyController : ControllerBase
{
    private readonly IAssyService _service;
    private readonly ILogger<AssyController> _logger;

    public AssyController(
        IAssyService service,
        ILogger<AssyController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AssyCreateDto dto)
    {
        _logger.LogInformation(
            "Assy create request: LotNumber={LotNumber}, STKs={Stks}",
            dto.LotNumber,
            string.Join(", ", dto.Stks ?? []));

        var result = await _service.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Created successfully");
    }

    [HttpPost("Acceptance")]
    [ProducesResponseType(typeof(PartHistoryDto), 201)]
    public async Task<IActionResult> Acceptance([FromBody] AssyAcceptanceDto dto)
    {
        _logger.LogInformation(
            "Assy acceptance request: StkNumber={StkNumber}",
            dto.StkNumber);

        var result = await _service.AcceptanceAsync(dto);
        return ResponseFormatter.Success(result, "Assy acceptance recorded successfully", 201);
    }

    [HttpPost("Finish")]
    public async Task<IActionResult> Finish([FromBody] AssyBoxCreateDto dto)
    {
        _logger.LogInformation(
            "Assy finish request: LotNumber={LotNumber}, BoxName={BoxName}",
            dto.LotNumber,
            dto.BoxName);

        var result = await _service.FinishAsync(dto);
        return ResponseFormatter.Success(result, "Finished successfully");
    }

    [HttpPost("Delivered")]
    public async Task<IActionResult> Delivered([FromBody] AssyBoxDelivered dto)
    {
        _logger.LogInformation(
            "Assy delivered request: BoxNames={BoxNames}",
            string.Join(", ", dto.BoxNames));

        var result = await _service.CreateDeliveredAsync(dto);
        return ResponseFormatter.Success(result, "Delivered successfully");
    }
}