using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IActivityLogService
{
    Task<PaginatedList<ActivityLogDto>> GetAllAsync(ActivityLogFilter filter);
    Task<List<ActivityLogDto>> GetAllWithoutPagination(ActivityLogFilter filter);
    Task<ActivityLogDetailDto> GetByIdAsync(int id);
    Task<ActivityLogDetailDto> CreateAsync(ActivityLogCreateDto dto);
    Task LogAsync(string action, string reference, string? referenceId, string description);
    IDisposable SuppressLogs(params Type[] types);
}
