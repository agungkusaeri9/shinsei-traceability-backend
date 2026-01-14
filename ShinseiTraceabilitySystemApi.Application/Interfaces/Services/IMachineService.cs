using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IMachineService
{
    Task<PaginatedList<MachineDto>> GetAllAsync(MachineFilter filter);
    Task<List<MachineDto>> GetAllWithoutPagination(MachineFilter filter);
    Task<MachineDto> CreateAsync(MachineCreateDto dto);
    Task<MachineDto?> GetByIdAsync(int id);
    Task<MachineDto?> UpdateAsync(int id, MachineUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}
