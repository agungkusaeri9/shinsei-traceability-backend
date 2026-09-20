using ShinseiTraceabilitySystemApi.Application.Dtos;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface IAssyService
{
    Task<List<AssyDto>> CreateAsync(AssyCreateDto dto);
    Task<AssyBoxDto> FinishAsync(AssyBoxCreateDto dto);
}