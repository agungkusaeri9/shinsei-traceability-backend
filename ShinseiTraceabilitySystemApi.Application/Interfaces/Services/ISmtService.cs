using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ISmtService
{
    Task<SmtResponseDto> CreateAsync(SmtRegisterDto dto);
}
