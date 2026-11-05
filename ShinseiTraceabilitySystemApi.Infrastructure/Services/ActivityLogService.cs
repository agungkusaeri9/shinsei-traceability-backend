using System.Linq.Expressions;
using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class ActivityLogService : IActivityLogService
{
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly AppDbContext? _dbContext;

    public ActivityLogService(
        IActivityLogRepository activityLogRepository,
        AppDbContext? dbContext = null)
    {
        _activityLogRepository = activityLogRepository;
        _dbContext = dbContext;
    }

    public async Task<PaginatedList<ActivityLogDto>> GetAllAsync(ActivityLogFilter filter)
    {
        var predicate = BuildPredicate(filter);
        var data = await _activityLogRepository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: predicate,
            orderBy: q => q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
        );

        var dtoList = data.Items.Adapt<List<ActivityLogDto>>();
        return new PaginatedList<ActivityLogDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<ActivityLogDto>> GetAllWithoutPagination(ActivityLogFilter filter)
    {
        var predicate = BuildPredicate(filter);
        var data = await _activityLogRepository.GetAllAsync(
            filter: predicate,
            orderBy: q => q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
        );

        return data.Adapt<List<ActivityLogDto>>();
    }

    public async Task<ActivityLogDetailDto> GetByIdAsync(int id)
    {
        var entity = await _activityLogRepository.GetByIdAsync(id);
        if (entity == null)
            throw new KeyNotFoundException("Activity log not found.");

        return entity.Adapt<ActivityLogDetailDto>();
    }

    public async Task<ActivityLogDetailDto> CreateAsync(ActivityLogCreateDto dto)
    {
        var entity = dto.Adapt<ActivityLog>();
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        var saved = await _activityLogRepository.AddAsync(entity);
        return saved.Adapt<ActivityLogDetailDto>();
    }

    public Task LogAsync(string action, string reference, string? referenceId, string description)
    {
        if (_dbContext == null)
            throw new InvalidOperationException("Activity log context is not available.");

        return _dbContext.LogActivityAsync(action, reference, referenceId, description);
    }

    public IDisposable SuppressLogs(params Type[] types)
    {
        if (_dbContext == null)
            throw new InvalidOperationException("Activity log context is not available.");

        return _dbContext.ExcludeActivityLogs(types);
    }

    private static Expression<Func<ActivityLog, bool>> BuildPredicate(ActivityLogFilter filter)
    {
        var endDateInclusive = filter.EndDate?.Date.AddDays(1).AddTicks(-1);

        return x =>
            (string.IsNullOrEmpty(filter.Search) ||
             (x.Username != null && x.Username.Contains(filter.Search)) ||
             x.Reference.Contains(filter.Search) ||
             (x.ReferenceId != null && x.ReferenceId.Contains(filter.Search)) ||
             x.Action.Contains(filter.Search) ||
             (x.Description != null && x.Description.Contains(filter.Search)) ||
             (x.Endpoint != null && x.Endpoint.Contains(filter.Search))) &&
            (!filter.UserId.HasValue || x.UserId == filter.UserId.Value) &&
            (string.IsNullOrEmpty(filter.Username) || (x.Username != null && x.Username.Contains(filter.Username))) &&
            (string.IsNullOrEmpty(filter.Reference) || x.Reference == filter.Reference) &&
            (string.IsNullOrEmpty(filter.ReferenceId) || x.ReferenceId == filter.ReferenceId) &&
            (string.IsNullOrEmpty(filter.Action) || x.Action == filter.Action) &&
            (!filter.StartDate.HasValue || x.CreatedAt >= filter.StartDate.Value) &&
            (!endDateInclusive.HasValue || x.CreatedAt <= endDateInclusive.Value);
    }
}
