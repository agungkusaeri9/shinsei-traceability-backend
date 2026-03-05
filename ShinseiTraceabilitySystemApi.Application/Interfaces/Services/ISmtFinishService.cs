using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface ISmtFinishService
    {
        Task<SmtPartFinishDto> CreateAsync (SmtPartFinishCreateDto dto);
        Task DeleteAsync (int id);
        Task<SmtPartFinishDto> GetByIdAsync (int id);
        Task<PaginatedList<SmtPartFinishDto>> GetPaginatedAsync (SmtPartFinishFilter filter);
    }
}