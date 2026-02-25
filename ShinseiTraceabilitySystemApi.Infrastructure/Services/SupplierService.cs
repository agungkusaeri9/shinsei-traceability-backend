using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _supplierRepo;

    public SupplierService(ISupplierRepository supplierRepo)
    {
        _supplierRepo = supplierRepo;
    }

    public async Task<PaginatedList<SupplierDto>> GetAllAsync(SupplierFilter filter)
    {
        var data = await _supplierRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Code.Contains(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         (x.Address != null && x.Address.Contains(filter.Search)) ||
                         (x.Phone != null && x.Phone.Contains(filter.Search)) ||
                         (x.Fax != null && x.Fax.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id)
        );
        var dtoList = data.Items.Adapt<List<SupplierDto>>();
        return new PaginatedList<SupplierDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<SupplierDto> CreateAsync(SupplierCreateDto dto)
    {
        var entity = dto.Adapt<Supplier>();
        var check = await _supplierRepo.GetByAsync(x => x.Code == entity.Code);
        if (check != null) throw new InvalidCastException("Supplier already exists.");

        var savedEntity = await _supplierRepo.AddAsync(entity);
        return savedEntity.Adapt<SupplierDto>();
    }

    public async Task<SupplierDto?> GetByIdAsync(int id)
    {
        var result = await _supplierRepo.GetByIdAsync(id);
        if (result == null) throw new KeyNotFoundException("Supplier not found.");

        return result.Adapt<SupplierDto?>();
    }

    public async Task<SupplierDto?> UpdateAsync(int id, SupplierUpdateDto dto)
    {
        var existing = await _supplierRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Supplier not found.");

        var duplicate = await _supplierRepo.GetByAsync(x =>
            x.Code == dto.Code &&
            x.Id != id);
        if (duplicate != null)
            throw new InvalidOperationException("Supplier already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updatedEntity = await _supplierRepo.UpdateAsync(existing);
        return updatedEntity.Adapt<SupplierDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _supplierRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("Supplier not found.");
        await _supplierRepo.DeleteAsync(existing);
        return true;
    }

    public async Task<List<SupplierDto>> GetAllWithoutPagination(SupplierFilter filter)
    {
        var suppliers = await _supplierRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Code.Contains(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         (x.Address != null && x.Address.Contains(filter.Search)) ||
                         (x.Phone != null && x.Phone.Contains(filter.Search)) ||
                         (x.Fax != null && x.Fax.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Name)
        );
        var supplierDtos = suppliers.Adapt<List<SupplierDto>>();
        return supplierDtos;
    }
}

