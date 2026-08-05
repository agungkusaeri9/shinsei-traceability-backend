using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ILocationService
{
    Task<PaginatedList<LocationDto>> GetAllAsync(BaseFilter filter);
    Task<PaginatedList<LocationFlatDto>> GetFlatLocationsAsync(BaseFilter filter);
    Task<LocationDto?> GetByIdAsync(int id);
    Task<byte[]> GenerateLocationQrPdfAsync(LocationQrFilterDto filter);
}
