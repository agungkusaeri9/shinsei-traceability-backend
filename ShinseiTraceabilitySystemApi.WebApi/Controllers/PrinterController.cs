using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.WebApi.Helpers;

namespace ShinseiTraceabilitySystemApi.WebApi.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class PrinterController: ControllerBase
{
    private readonly IPrinterService _service;
    private readonly IPrinterConfigService _configService;

    public PrinterController(IPrinterService service, IPrinterConfigService configService)
    {
        _service = service;
        _configService = configService;
    }

    [HttpGet("config")]
    public async Task<IActionResult> GetAllConfig([FromQuery] PrinterConfigFilter filter)
    {
        if (filter.Paginate == false)
        {
            var data = await _configService.GetAllWithoutPagination(filter);
            return ResponseFormatter.Success(data, "Retrieved successfully");
        }
        var result = await _configService.GetAllAsync(filter);
        return ResponseFormatter.SuccessWithPagination(result, "Retrieved successfully");
    }

    [HttpGet("config/{id}")]
    public async Task<IActionResult> GetConfigById(int id)
    {
        var result = await _configService.GetByIdAsync(id);
        return ResponseFormatter.Success(result, "Retrieved successfully");
    }

    [HttpPost("config")]
    public async Task<IActionResult> CreateConfig([FromBody] PrinterConfigCreateDto dto)
    {
        var result = await _configService.CreateAsync(dto);
        return ResponseFormatter.Success(result, "Created successfully");
    }

    [HttpPut("config/{id}")]
    public async Task<IActionResult> UpdateConfig(int id, [FromBody] PrinterConfigUpdateDto dto)
    {
        var result = await _configService.UpdateAsync(id, dto);
        return ResponseFormatter.Success(result, "Updated successfully");
    }

    [HttpDelete("config/{id}")]
    public async Task<IActionResult> DeleteConfig(int id)
    {
        await _configService.DeleteAsync(id);
        return ResponseFormatter.Success(null, "Deleted successfully");
    }

    [HttpGet]
    public async Task<IActionResult> Print()
    {   
        string text = "STK0000042";
        string pddm = "PDDM000012";
        string part = "TSDOX-SIXMKM";
        string rak = "RAK-A1.2";
        string qty = "200";

        int qrX = 20;      // 2.0mm from left
        int qrY = 5;      // 2.0mm from top
        int cellWidth = 4; // dots per QR cell — bigger = larger QR

        // Rough QR physical size estimate for text positioning:
        // "HELLO" is short -> likely Version 1-2 QR (~21-25 modules + quiet zone)
        // At 4 dots/cell, 8 dots/mm (203dpi) -> width ~ (25*4)/8*10 = 1250 (0.1mm units) = 12.5mm
        int estimatedQrWidthIn01mm = 120; // adjust after first print based on actual result
        int gap = 10; // 2mm gap
        int textX = qrX + estimatedQrWidthIn01mm + gap;
        int textYPDDM = qrY + 17; // rough vertical centering, adjust after first print
        int textYPART = qrY + 42;
        int textYQTY = qrY + 67;
        int textYRAK = qrY + 92;
        int textYSTK = qrY + 117;

        string tpcl =
            "{D0181,0400,0151|}\r\n" +
            "{C|}\r\n" +
            $"{{XB00;{qrX:D4},{qrY:D4},T,L,{cellWidth:D2},A,0,M2={text}|}}\r\n" +
            $"{{PC000;{textX:D4},{textYPDDM:D4},05,05,J,00,B={pddm}|}}\r\n" + // PDDM
            $"{{PC000;{textX:D4},{textYPART:D4},05,05,J,00,B={part}|}}\r\n" + // PART NO
            $"{{PC000;{textX:D4},{textYQTY:D4},05,05,J,00,B={qty}|}}\r\n" + // QTY
            $"{{PC000;{textX:D4},{textYRAK:D4},05,05,J,00,B={rak}|}}\r\n" + // RAK
            $"{{PC000;{textX:D4},{textYSTK:D4},05,05,J,00,B={text}|}}\r\n" + // STK
            "{XS;I,0001,0000C5200|}\r\n" +
            "<xpml></page></xpml><xpml><end/></xpml>";

        await _service.PrintAsync("192.168.245.247", 9100, tpcl);

        return ResponseFormatter.Success(null, "success");
    }

    [HttpPost("PartAcceptance")]
    public async Task<IActionResult> PrintPartAcceptance(PrintPartAcceptance dto)
    {   
        int qrX = 20;      // 2.0mm from left
        int qrY = 5;      // 2.0mm from top
        int cellWidth = 4; // dots per QR cell — bigger = larger QR

        // Rough QR physical size estimate for text positioning:
        // "HELLO" is short -> likely Version 1-2 QR (~21-25 modules + quiet zone)
        // At 4 dots/cell, 8 dots/mm (203dpi) -> width ~ (25*4)/8*10 = 1250 (0.1mm units) = 12.5mm
        int estimatedQrWidthIn01mm = 120; // adjust after first print based on actual result
        int gap = 10; // 2mm gap
        int textX = qrX + estimatedQrWidthIn01mm + gap;
        int textYPDDM = qrY + 17; // rough vertical centering, adjust after first print
        int textYPART = qrY + 42;
        int textYQTY = qrY + 67;
        int textYRAK = qrY + 92;
        int textYSTK = qrY + 117;

        string tpcl =
            "{D0181,0400,0151|}\r\n" +
            "{C|}\r\n" +
            $"{{XB00;{qrX:D4},{qrY:D4},T,L,{cellWidth:D2},A,0,M2={dto.STK}|}}\r\n" +
            $"{{PC000;{textX:D4},{textYPDDM:D4},05,05,H,00,B={dto.Pddm}|}}\r\n" + // PDDM
            $"{{PC000;{textX:D4},{textYPART:D4},05,05,H,00,B={dto.PartNo}|}}\r\n" + // PART NO
            $"{{PC000;{textX:D4},{textYQTY:D4},05,05,H,00,B={dto.Qty}|}}\r\n" + // QTY
            $"{{PC000;{textX:D4},{textYRAK:D4},05,05,H,00,B={dto.Rak}|}}\r\n" + // RAK
            $"{{PC000;{textX:D4},{textYSTK:D4},05,05,H,00,B={dto.STK}|}}\r\n" + // STK
            "{XS;I,0001,0000C5200|}\r\n" +
            "<xpml></page></xpml><xpml><end/></xpml>";

        await _service.PrintAsync(dto.IP, 9100, tpcl);

        return ResponseFormatter.Success(null, "success");
    }
}