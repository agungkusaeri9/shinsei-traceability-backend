using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ISmtService
{
    Task<List<SmtResponseDto>> CreateAsync(SmtRegisterDto dto);
    Task<List<SmtResponseDto>> FinishAsync(SmtFinishDto dto);
    Task<PaginatedList<SmtResponseDto>> GetByAsync(SmtFilter filter);
}
