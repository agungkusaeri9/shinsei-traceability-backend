using Microsoft.AspNetCore.Http;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services
{
    public interface IPartService
    {
        Task<PaginatedList<PartNewDto>> GetAllAsync(PartFilter filter);
        Task<List<PartNewDto>> GetAllWithoutPagination(PartFilter filter);
        Task<PartDto> CreateAsync(PartCreateDto dto);
        Task<PartNewDto?> GetByIdAsync(int id);
        Task<PartDto?> UpdateAsync(int id, PartUpdateDto dto);
        Task<bool> DeleteAsync(int id);
        Task<string> GenerateSTKAsync(string partCode);

        Task<PartNewDto?> GetByCodeAsync(string code);
        Task ImportExcelAsync(IFormFile file);
        Task ImportLocationMasterAsync(IFormFile file, List<string>? sheetNames);
        Task<object> ImportExcelPartLocationAsync(IFormFile file);
        Task<object> ImportExcelPartLocationWh1ResinAsync(IFormFile file);
        Task<object> ImportExcelPartLocationWh1CoilAsync(IFormFile file);
        Task ImportMasterPartAsync(IFormFile file);
        Task<object> ImportPartSupplierCustomerAsync(IFormFile file, int? areaId = null);
        Task<object> ImportPartSupplierCustomerWh1Async(IFormFile file);
        Task<object> ImportPartSupplierCustomerWh2Async(IFormFile file);
        Task<object> ComparePartsWh1AndWh2Async(IFormFile fileWh1, IFormFile fileWh2);
        Task AssignLocationsAsync(int partId, PartAssignLocationRequestDto request);
    }
}
