using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IAssyFinishService
    {
        Task<AssyFinishDto> CreateAsync(AssyFinishCreateDto dto);
        Task DeleteAsync(int id);
        Task<AssyFinishDto> GetByIdAsync(int id);
        Task<PaginatedList<AssyFinishDto>> GetPaginatedAsync(AssyFinishFilter filter);
        Task<AssyFinishDetailDto> GetDetailAsync(string smtLotNumber);
    }
} 