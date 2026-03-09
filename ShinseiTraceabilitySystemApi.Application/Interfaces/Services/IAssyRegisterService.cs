using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IAssyRegisterService
    {
        Task<AssyRegisterDto> CreateAsync(AssyRegisterCreateDto dto);
        Task DeleteAsync(int id);
        Task<AssyRegisterDto> GetByIdAsync(int id);
        Task<PaginatedList<AssyRegisterDto>> GetPaginatedAsync(AssyRegisterFilter filter);
        Task<AssyRegisterDetailDto> GetDetailAsync(string smtLotNumber);
    }
}