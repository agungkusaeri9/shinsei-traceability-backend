using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IAssyService
{
    Task<AssyDto> CreateAsync(AssyCreateDto dto);
    Task<AssyBoxDto> FinishAsync(AssyBoxCreateDto dto);
    Task<AssyBoxDto> CreateDeliveredAsync(AssyBoxDelivered dto);
}