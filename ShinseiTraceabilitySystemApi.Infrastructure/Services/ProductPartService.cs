using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class ProductPartService : IProductPartService
{
    private readonly IProductPartRepository _productPartRepo;
    private readonly IProductRepository _productRepo;
    private readonly IPartRepository _partRepo;
    private readonly ILineRepository _lineRepo;
    private readonly IMachineRepository _machineRepo;
    private readonly AppDbContext _dbContext;

    public ProductPartService(
        IProductPartRepository productPartRepo,
        IProductRepository productRepo,
        IPartRepository partRepo,
        ILineRepository lineRepo,
        IMachineRepository machineRepo,
        AppDbContext dbContext)
    {
        _productPartRepo = productPartRepo;
        _productRepo = productRepo;
        _partRepo = partRepo;
        _lineRepo = lineRepo;
        _machineRepo = machineRepo;
        _dbContext = dbContext;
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

    public async Task<List<ProductPartDto>> CreateAsync(List<ProductPartCreateDto> dtos)
    {
        if (dtos == null || dtos.Count == 0)
            throw new InvalidOperationException("At least one product part is required.");
        if (dtos.GroupBy(x => new { x.ProductId, x.PartId }).Any(g => g.Count() > 1))
            throw new InvalidOperationException("Duplicate product parts in request.");

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        foreach (var dto in dtos)
        {
            await ValidateAsync(dto.ProductId, dto.PartId, dto.LineId, dto.MachineId, dto.Quantity);
            if (await _productPartRepo.ExistsAsync(x => x.ProductId == dto.ProductId && x.PartId == dto.PartId))
                throw new InvalidOperationException("ProductPart already exists.");
        }

        var result = new List<ProductPartDto>();
        foreach (var dto in dtos)
        {
            var saved = await _productPartRepo.AddAsync(dto.Adapt<ProductPart>());
            result.Add((await GetByIdAsync(saved.Id))!);
        }
        await transaction.CommitAsync();
        return result;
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

        await ValidateAsync(dto.ProductId, dto.PartId, dto.LineId, dto.MachineId, dto.Quantity);
        var duplicate = await _productPartRepo.GetByAsync(x =>
            x.ProductId == dto.ProductId && x.PartId == dto.PartId && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("ProductPart already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updated = await _productPartRepo.UpdateAsync(existing);
        return await GetByIdAsync(updated.Id);
    }

    private async Task ValidateAsync(int productId, int partId, int? lineId, int? machineId, int quantity)
    {
        if (quantity <= 0) throw new InvalidOperationException("Quantity must be greater than zero.");
        if (!await _productRepo.ExistsAsync(x => x.Id == productId))
            throw new KeyNotFoundException("Product not found.");
        if (!await _partRepo.ExistsAsync(x => x.Id == partId))
            throw new KeyNotFoundException("Part not found.");
        if (lineId.HasValue && !await _lineRepo.ExistsAsync(x => x.Id == lineId.Value))
            throw new KeyNotFoundException("Line not found.");
        if (machineId.HasValue && !await _machineRepo.ExistsAsync(x => x.Id == machineId.Value))
            throw new KeyNotFoundException("Machine not found.");
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _productPartRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("ProductPart not found.");
        await _productPartRepo.DeleteAsync(existing);
        return true;
    }
}
