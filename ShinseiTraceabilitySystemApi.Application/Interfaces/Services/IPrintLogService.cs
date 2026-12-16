using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IPrintLogService
{
    Task AppendAsync(PrintLogEntry entry, CancellationToken cancellationToken = default);
    Task UpdateAsync(PrintLogEntry entry, CancellationToken cancellationToken = default);
    Task<PaginatedList<PrintLogDto>> GetLogsAsync(PrintLogFilter filter, CancellationToken cancellationToken = default);
    Task<List<PrintLogDto>> GetLogsWithoutPaginationAsync(PrintLogFilter filter, CancellationToken cancellationToken = default);
    Task<PrintLogEntry?> GetEntryByIdAsync(string id, CancellationToken cancellationToken = default);
}
