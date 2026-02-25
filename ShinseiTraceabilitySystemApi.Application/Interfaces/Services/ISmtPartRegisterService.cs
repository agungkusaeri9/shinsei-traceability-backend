using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services 
{
    public interface ISmtPartRegisterService
    {
        Task<SmtPartRegisterDto> CreateAsync(SmtPartRegisterCreateDto dto);
        Task<SmtPartRegisterDto> UpdateAsync(int id, SmtPartRegisterUpdateDto dto);
        Task DeleteAsync(int id);
        Task<SmtPartRegisterDto> GetByIdAsync(int id);
        Task<PaginatedList<SmtPartRegisterDto>> GetPaginatedAsync(SmtPartRegisterFilter filter);
    }
}