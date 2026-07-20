using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Domain.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IPartAcceptanceService
{
    Task<PaginatedList<PartAcceptanceDto>> GetAllAsync(PartAcceptanceFilter filter);
    Task<List<PartAcceptanceDto>> GetAllWithoutPagination(PartAcceptanceFilter filter);
    Task<PartAcceptanceDto> GetByIdAsync(int id);
    Task<PartAcceptanceFullDto> GetByStkNumberAsync(string stkNumber);
    Task<PartAcceptanceDto> CreateAsync(PartAcceptanceCreateDto dto);
    Task<PartAcceptanceDto?> UpdateAsync(int id, PartAcceptanceUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
