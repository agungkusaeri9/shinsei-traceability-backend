using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPCBModelService
    {
        Task<PaginatedList<PCBModelDto>> GetAllAsync(PCBModelFilter filter);
        Task<List<PCBModelDto>> GetAllWithoutPagination(PCBModelFilter filter);
        Task<PCBModelDto> CreateAsync(PCBModelCreateDto dto);
        Task<PCBModelDto?> GetByIdAsync(int id);
        Task<PCBModelDto?> UpdateAsync(int id, PCBModelUpdateDto dto);
        Task<bool> DeleteAsync(int id);
    }
}