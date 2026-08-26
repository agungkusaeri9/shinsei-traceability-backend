using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ILocationService
{
    Task<PaginatedList<LocationDto>> GetAllAsync(BaseFilter filter);
    Task<PaginatedList<LocationFlatDto>> GetFlatLocationsAsync(BaseFilter filter);
    Task<LocationDto?> GetByIdAsync(int id);
    Task<LocationDto> CreateAsync(LocationCreateDto dto);
    Task<LocationDto?> UpdateAsync(int id, LocationUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<byte[]> GenerateLocationQrPdfAsync(LocationQrFilterDto filter);
    Task<LocationCheckStkResultDto> CheckLocationByStkAsync(string stk, string? shelf = null, string? bin = null, string? rack = null);
}
