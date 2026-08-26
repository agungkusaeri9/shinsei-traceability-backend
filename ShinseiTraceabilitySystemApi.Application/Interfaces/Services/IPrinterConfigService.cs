using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IPrinterConfigService
{
    Task<PaginatedList<PrinterConfigDto>> GetAllAsync(PrinterConfigFilter filter);
    Task<List<PrinterConfigDto>> GetAllWithoutPagination(PrinterConfigFilter filter);
    Task<PrinterConfigDto> GetByIdAsync(int id);
    Task<PrinterConfigDto> CreateAsync(PrinterConfigCreateDto dto);
    Task<PrinterConfigDto?> UpdateAsync(int id, PrinterConfigUpdateDto dto);
    Task DeleteAsync(int id);
}
