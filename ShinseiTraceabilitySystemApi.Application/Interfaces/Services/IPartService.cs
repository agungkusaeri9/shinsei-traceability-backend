using Microsoft.AspNetCore.Http;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPartService
    {
        Task<PaginatedList<PartDto>> GetAllAsync(PartFilter filter);
        Task<List<PartDto>> GetAllWithoutPagination(PartFilter filter);
        Task<PartDto> CreateAsync(PartCreateDto dto);
        Task<PartDto?> GetByIdAsync(int id);
        Task<PartDto?> UpdateAsync(int id, PartUpdateDto dto);
        Task<bool> DeleteAsync(int id);
        Task<string> GenerateSTKAsync(string partCode);

        Task<PartDto?> GetByCodeAsync(string code);
        Task ImportExcelAsync(IFormFile file);
    }
}
