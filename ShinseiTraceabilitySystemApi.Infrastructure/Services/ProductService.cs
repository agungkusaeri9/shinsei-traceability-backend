using System.Transactions;
using Mapster;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using System.Linq;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepo;
    private readonly IPartRepository _partRepo;
    private readonly IProductPartRepository _productPartRepo;
    private readonly IPartBatchRepository _partBatchRepo;
    private readonly IAreaService _areaService;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository productRepo,
        IPartRepository partRepo,
        IProductPartRepository productPartRepository,
        IPartBatchRepository partBatchRepo,
        IAreaService areaService,
        ILogger<ProductService> logger)
    {
        _productRepo = productRepo;
        _partRepo = partRepo;
        _productPartRepo = productPartRepository;
        _partBatchRepo = partBatchRepo;
        _areaService = areaService;
        _logger = logger;
    }

    public async Task<PaginatedList<ProductDto>> GetAllAsync(ProductFilter filter)
    {
        var data = await _productRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         x.Code.Contains(filter.Search) ||
                         (x.Description != null && x.Description.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ProductParts.Part,ProductParts.Line,ProductParts.Machine,Customer"
        );
        var dtoList = data.Items.Adapt<List<ProductDto>>();
        
        // Map ProductParts to Parts property in DTO
        foreach (var dto in dtoList)
        {
            var entity = data.Items.FirstOrDefault(x => x.Id == dto.Id);
            if (entity != null)
            {
                dto.CustomerName = entity.Customer?.Name;
                dto.Parts = entity.ProductParts.OrderBy(mp => mp.JetNumber).Select(mp => new PartProductDto
                {
                    ProductPartId = mp.Id,
                    Id = mp.PartId,
                    Name = mp.Part?.Name,
                    Code = mp.Part?.Code,
                    JetNumber = mp.JetNumber,
                    Quantity = mp.Quantity,
                    LineId = mp.LineId,
                    MachineId = mp.MachineId,
                    CreatedAt = mp.Part?.CreatedAt,
                    UpdatedAt = mp.Part?.UpdatedAt
                }).ToList();
            }
        }
        
        return new PaginatedList<ProductDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<ProductDto>> GetAllWithoutPagination(ProductFilter filter)
    {
        var data = await _productRepo.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         x.Code.Contains(filter.Search) ||
                         (x.Description != null && x.Description.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ProductParts.Part,ProductParts.Line,ProductParts.Machine,Customer"
        );
        var dtoList = data.Adapt<List<ProductDto>>();
        
        // Map ProductParts to Parts property in DTO
        foreach (var dto in dtoList)
        {
            var entity = data.FirstOrDefault(x => x.Id == dto.Id);
            if (entity != null)
            {
                dto.CustomerName = entity.Customer?.Name;
                dto.Parts = entity.ProductParts.OrderBy(mp => mp.JetNumber).Select(mp => new PartProductDto
                {
                    ProductPartId = mp.Id,
                    Id = mp.PartId,
                    Name = mp.Part?.Name,
                    Code = mp.Part?.Code,
                    JetNumber = mp.JetNumber,
                    Quantity = mp.Quantity,
                    LineId = mp.LineId,
                    MachineId = mp.MachineId,
                    CreatedAt = mp.Part?.CreatedAt,
                    UpdatedAt = mp.Part?.UpdatedAt
                }).ToList();
            }
        }
        
        return dtoList;
    }

    public async Task<PaginatedList<ProductStkDto>> GetProductStksAsync(ProductFilter filter)
    {
        var data = await _productRepo.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.Name.Contains(filter.Search) ||
                         x.Code.Contains(filter.Search) ||
                         (x.Description != null && x.Description.Contains(filter.Search)),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "ProductParts.Part,ProductParts.Line,ProductParts.Machine,Customer"
        );
        
        var dtoList = data.Items.Select(x => new ProductStkDto
        {
            Id = x.Id,
            Name = x.Name,
            Code = x.Code,
            Description = x.Description,
            CustomerId = x.CustomerId,
            CustomerName = x.Customer?.Name,
            Parts = x.ProductParts.Select(mp => new PartStkDto
            {
                ProductPartId = mp.Id,
                Id = mp.PartId,
                InventoryCode = mp.Part?.Code ?? string.Empty,
                PartNumber = mp.Part?.Name ?? string.Empty,
                PartName = mp.Part?.Desc ?? string.Empty,
                JetNumber = mp.JetNumber,
                Qty = mp.Quantity,
                LineId = mp.LineId,
                MachineId = mp.MachineId
            }).ToList()
        }).ToList();

        return new PaginatedList<ProductStkDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<ProductStkDto> GetProductStkByIdAsync(int id)
    {
        var entity = await _productRepo.GetByAsync(x => x.Id == id, includeProperties: "ProductParts.Part,ProductParts.Line,ProductParts.Machine,Customer");
        if (entity == null) throw new KeyNotFoundException("Product not found.");
        
        var partIds = entity.ProductParts.Select(mp => mp.PartId).ToList();
        
        var partBatches = await _partBatchRepo.GetAllAsync(
            filter: x => partIds.Contains(x.PartId) && x.Status == "AVAILABLE",
            orderBy: q => q.OrderBy(x => x.StkNumber),
            includeProperties: "PartHistories.Area"
        );

        var validBatches = new List<PartBatch>();
        foreach (var pb in partBatches)
        {
            var latestHistory = pb.PartHistories
                .OrderByDescending(h => h.CreatedAt)
                .FirstOrDefault();

            if (latestHistory != null 
                && latestHistory.Area != null 
                && latestHistory.Action == ShinseiTraceabilitySystemApi.Domain.Enums.PartBatchHistoryAction.StockIn
                && await _areaService.IsWarehouseAreaAsync(latestHistory.Area.Name))
            {
                validBatches.Add(pb);
            }
        }
        
        var stkMap = validBatches
            .GroupBy(x => x.PartId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.StkNumber).ToList());

        var oldestStkMap = validBatches
            .GroupBy(x => x.PartId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(x => x.CreatedAt).Select(x => x.StkNumber).FirstOrDefault()
            );
        
        var dto = new ProductStkDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Code = entity.Code,
            Description = entity.Description,
            CustomerId = entity.CustomerId,
            CustomerName = entity.Customer?.Name,
            Parts = entity.ProductParts.Select(mp => new PartStkDto
            {
                ProductPartId = mp.Id,
                Id = mp.Id,
                PartId = mp.PartId,
                InventoryCode = mp.Part?.Code ?? string.Empty,
                PartNumber = mp.Part?.Name ?? string.Empty,
                PartName = mp.Part?.Desc ?? string.Empty,
                JetNumber = mp.JetNumber,
                Qty = mp.Quantity,
                LineId = mp.LineId,
                MachineId = mp.MachineId,
                Stks = stkMap.TryGetValue(mp.PartId, out var stks) ? stks : new List<string>(),
                StkSelected = oldestStkMap.TryGetValue(mp.PartId, out var selected) ? selected : null
            }).ToList()
        };
        
        return dto;
    }

    public async Task<ProductDto> CreateAsync(ProductCreateDto dto)
    {
        var entity = dto.Adapt<Product>();
        entity.CustomerId = dto.CustomerId;
        var check = await _productRepo.GetByAsync(x => x.Name == entity.Name);
        if (check != null) throw new InvalidCastException("Product already exists.");

        var savedEntity = await _productRepo.AddAsync(entity);
        return savedEntity.Adapt<ProductDto>();
    }

    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var entity = await _productRepo.GetByAsync(x => x.Id == id, includeProperties: "ProductParts.Part,ProductParts.Line,ProductParts.Machine,Customer");
        if (entity == null) throw new KeyNotFoundException("Product not found.");
        
        var dto = entity.Adapt<ProductDto>();
        dto.CustomerName = entity.Customer?.Name;
        dto.Parts = entity.ProductParts.OrderBy(mp => mp.JetNumber).Select(mp => new PartProductDto
        {
            ProductPartId = mp.Id,
            Id = mp.PartId,
            Name = mp.Part?.Name,
            Code = mp.Part?.Code,
            JetNumber = mp.JetNumber,
            Quantity = mp.Quantity,
            LineId = mp.LineId,
            MachineId = mp.MachineId,
            CreatedAt = mp.Part?.CreatedAt,
            UpdatedAt = mp.Part?.UpdatedAt
        }).ToList();
        
        return dto;
    }

    public async Task<ProductDto?> UpdateAsync(int id, ProductUpdateDto dto)
    {
        var existing = await _productRepo.GetByAsync(x => x.Id == id, includeProperties: "ProductParts");
        if (existing == null) throw new KeyNotFoundException("Product not found.");

        dto.Adapt(existing);
        existing.CustomerId = dto.CustomerId;

        var updatedEntity = await _productRepo.UpdateAsync(existing);
        
        // Re-fetch to get included data for DTO mapping
        var reFetched = await _productRepo.GetByAsync(x => x.Id == updatedEntity.Id, includeProperties: "ProductParts.Part,ProductParts.Line,ProductParts.Machine,Customer");
        
        if (reFetched == null)
        {
            // Should not happen as we just updated it, but for safety
            return updatedEntity.Adapt<ProductDto>();
        }

        var resultDto = reFetched.Adapt<ProductDto>();
        resultDto.CustomerName = reFetched.Customer?.Name;
        resultDto.Parts = reFetched.ProductParts.Select(mp => new PartProductDto
        {
            ProductPartId = mp.Id,
            Id = mp.PartId,
            Name = mp.Part?.Name,
            Code = mp.Part?.Code,
            JetNumber = mp.JetNumber,
            Quantity = mp.Quantity,
            LineId = mp.LineId,
            MachineId = mp.MachineId,
            CreatedAt = mp.Part?.CreatedAt,
            UpdatedAt = mp.Part?.UpdatedAt
        }).ToList();

        return resultDto;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        var existing = await _productRepo.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Product not found.");
        if (await _productRepo.ExistsAsync(product => product.Id == id && product.ProductParts.Any(part => part.Smts.Any())))
            throw new InvalidOperationException("Product has positions used by SMT and cannot be deleted.");
        await _productRepo.DeleteAsync(existing);
        transaction.Complete();
        return true;
    }
}
