using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class ProductPartService : IProductPartService
{
    private readonly IProductPartRepository _productPartRepo;
    private readonly IProductRepository _productRepo;
    private readonly IPartRepository _partRepo;
    private readonly ILineRepository _lineRepo;
    private readonly IMachineRepository _machineRepo;

    public ProductPartService(
        IProductPartRepository productPartRepo,
        IProductRepository productRepo,
        IPartRepository partRepo,
        ILineRepository lineRepo,
        IMachineRepository machineRepo)
    {
        _productPartRepo = productPartRepo;
        _productRepo = productRepo;
        _partRepo = partRepo;
        _lineRepo = lineRepo;
        _machineRepo = machineRepo;
    }

    public async Task<PaginatedList<ProductPartDto>> GetAllAsync(ProductPartFilter filter)
    {
        var data = await _productPartRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         (x.Product != null && x.Product.Name.Contains(filter.Search)) ||
                         (x.Part != null && x.Part.Name.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "Product,Part,Line,Machine"
        );
        var dtoList = data.Items.Adapt<List<ProductPartDto>>();
        return new PaginatedList<ProductPartDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<ProductPartDto> CreateAsync(ProductPartCreateDto dto)
    {
        var existing = await _productPartRepo.GetByAsync(x => x.ProductId == dto.ProductId && x.PartId == dto.PartId);
        if (existing != null) throw new InvalidOperationException("ProductPart already exists.");

        var product = await _productRepo.GetByAsync(x => x.Id == dto.ProductId);
        if (product == null) throw new KeyNotFoundException("Product not found.");

        var part = await _partRepo.GetByAsync(x => x.Id == dto.PartId);
        if (part == null) throw new KeyNotFoundException("Part not found.");

        if (dto.LineId.HasValue && await _lineRepo.GetByAsync(x => x.Id == dto.LineId.Value) == null)
            throw new KeyNotFoundException("Line not found.");

        if (dto.MachineId.HasValue && await _machineRepo.GetByAsync(x => x.Id == dto.MachineId.Value) == null)
            throw new KeyNotFoundException("Machine not found.");

        var entity = dto.Adapt<ProductPart>();
        var savedEntity = await _productPartRepo.AddAsync(entity);

        var savedEntityWithIncludes = await _productPartRepo.GetByAsync(x => x.Id == savedEntity.Id, includeProperties: "Product,Part,Line,Machine");
        return savedEntityWithIncludes.Adapt<ProductPartDto>();
    }

    public async Task<ProductPartDto?> GetByIdAsync(int id)
    {
        var entity = await _productPartRepo.GetByAsync(x => x.Id == id, includeProperties: "Product,Part,Line,Machine");
        if (entity == null) throw new KeyNotFoundException("ProductPart not found.");
        return entity.Adapt<ProductPartDto>();
    }

    public async Task<ProductPartDto?> UpdateAsync(int id, ProductPartUpdateDto dto)
    {
        var existing = await _productPartRepo.GetByAsync(x => x.Id == id);
        if (existing == null) throw new KeyNotFoundException("ProductPart not found.");

        var product = await _productRepo.GetByAsync(x => x.Id == dto.ProductId);
        if (product == null) throw new KeyNotFoundException("Product not found.");

        var part = await _partRepo.GetByAsync(x => x.Id == dto.PartId);
        if (part == null) throw new KeyNotFoundException("Part not found.");

        if (dto.LineId.HasValue && await _lineRepo.GetByAsync(x => x.Id == dto.LineId.Value) == null)
            throw new KeyNotFoundException("Line not found.");

        if (dto.MachineId.HasValue && await _machineRepo.GetByAsync(x => x.Id == dto.MachineId.Value) == null)
            throw new KeyNotFoundException("Machine not found.");

        var duplicate = await _productPartRepo.GetByAsync(x => x.ProductId == dto.ProductId && x.PartId == dto.PartId && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("ProductPart already exists.");

        dto.Adapt(existing);
        var updatedEntity = await _productPartRepo.UpdateAsync(existing);

        var updatedEntityWithIncludes = await _productPartRepo.GetByAsync(x => x.Id == updatedEntity.Id, includeProperties: "Product,Part,Line,Machine");
        return updatedEntityWithIncludes.Adapt<ProductPartDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _productPartRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("ProductPart not found.");
        await _productPartRepo.DeleteAsync(existing);
        return true;
    }
}
