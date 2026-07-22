using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ILocationService
{
    Task<PaginatedList<LocationListDto>> GetAllAsync(BaseFilter filter);
    Task<LocationDto?> GetByIdAsync(int id);
}
