using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Interfaces.Services;

public interface ISupplierService
{
    Task<PaginatedList<SupplierDto>> GetAllAsync(SupplierFilter filter);
    Task<SupplierDto> CreateAsync(SupplierCreateDto dto);
    Task<SupplierDto?> GetByIdAsync(int id);
    Task<SupplierDto?> UpdateAsync(int id, SupplierUpdateDto dto);
    Task<bool> DeleteAsync(int id);
    Task<List<SupplierDto>> GetAllWithoutPagination(SupplierFilter filter);
    Task<Supplier> GetOrCreateAsync(string supplierName);
}

