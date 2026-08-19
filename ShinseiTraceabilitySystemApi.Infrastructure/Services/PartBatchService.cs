using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Common;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Diagnostics;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class PartBatchService : IPartBatchService
{
    private readonly IPartBatchRepository _repository;
    private readonly IPartRepository _partRepository;
    private readonly IProductPartRepository _productPartRepository;

    private readonly IProductRepository _productRepository;
    private readonly IPartHistoryService _historyService;
    private readonly IAreaRepository _areaRepository;
    private readonly IOrderItemRepository _orderItemRepository;

    public PartBatchService(
        IPartBatchRepository repository,
        IPartRepository partRepository,
        IProductPartRepository productPartRepository,
        IProductRepository productRepository,
        IPartHistoryService historyService,
        IAreaRepository areaRepository,
        IOrderItemRepository orderItemRepository)
    {
        _repository = repository;
        _partRepository = partRepository;
        _productPartRepository = productPartRepository;
        _productRepository = productRepository;
        _historyService = historyService;
        _areaRepository = areaRepository;
        _orderItemRepository = orderItemRepository;
    }

    public async Task<PaginatedList<PartBatchDto>> GetAllAsync(PartBatchFilter filter)
    {
        var data = await _repository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) ||
                         x.StkNumber.Contains(filter.Search),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Part,Part.Supplier,Part.Customer,Part.PartLocations,Part.PartLocations.Location,Part.PartLocations.Location.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Maker,Supplier,PartHistories"
        );

        var dtoList = PartBatchMapper.ToPartBatchDtoList(data.Items);

        return new PaginatedList<PartBatchDto>(
            dtoList,
            data.Page,
            data.Limit,
            data.TotalPages,
            data.Total
        );
    }

    public async Task<List<PartBatchDto>> GetAllWithoutPagination(PartBatchFilter filter)
    {
        var data = await _repository.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) || x.StkNumber.Contains(filter.Search),
            orderBy: q => q.OrderByDescending(x => x.Id)
        );
        return data.Adapt<List<PartBatchDto>>();
    }

    public async Task<PartBatchDto> GetByIdAsync(int id)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException("PartBatch not found.");
        return entity.Adapt<PartBatchDto>();
    }

    public async Task<PartBatchDto> CreateAsync(PartBatchCreateDto dto)
    {
        var part = await _partRepository.GetByIdAsync(dto.PartId);
        if (part == null) throw new KeyNotFoundException($"Part with ID {dto.PartId} not found.");

        var entity = dto.Adapt<PartBatch>();
        var check = await _repository.GetByAsync(x => x.StkNumber == entity.StkNumber);
        if (check != null) throw new InvalidCastException("PartBatch with this STKNumber already exists.");

        var saved = await _repository.AddAsync(entity);
        return saved.Adapt<PartBatchDto>();
    }

    public async Task<PartBatchDto?> UpdateAsync(int id, PartBatchUpdateDto dto)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("PartBatch not found.");

        var part = await _partRepository.GetByIdAsync(dto.PartId);
        if (part == null) throw new KeyNotFoundException($"Part with ID {dto.PartId} not found.");

        var duplicate = await _repository.GetByAsync(x => x.StkNumber == dto.StkNumber && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("PartBatch with this STKNumber already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updated = await _repository.UpdateAsync(existing);
        return updated.Adapt<PartBatchDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException("PartBatch not found.");

        await _repository.DeleteAsync(entity);
        return true;
    }

    public async Task<List<SelectedPartBatchDto>> GetAllPartBatchesByProductLotQuantity(
    int productId,
    int quantity)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null) throw new KeyNotFoundException($"Product with ID {productId} not found.");

        if (quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.");

        // 1. Ambil kebutuhan part per product
        var productParts = await _productPartRepository.GetAllAsync(
            filter: x => x.ProductId == productId,
            orderBy: q => q.OrderBy(x => x.Id)
        );

        if (!productParts.Any())
            throw new KeyNotFoundException(
                $"Product {product.Name} with ID {productId} does not have any parts."
            );

        // 2. Hitung total kebutuhan per PartId
        var requiredMap = productParts.ToDictionary(
            x => x.PartId,
            x => x.Quantity * quantity
        );

        var partIds = requiredMap.Keys.ToList();

        var usedBatchIds = (await _orderItemRepository.GetAllAsync(x => x.PartBatchId != 0))
            .Select(oi => oi.PartBatchId)
            .ToHashSet();

        // 3. Ambil batch part yang available
        var partBatches = await _repository.GetAllAsync(
            filter: x =>
                partIds.Contains(x.PartId) &&
                (x.Status == "AVAILABLE" || x.Status == "Available") &&
                (x.ExpiredDate == null || x.ExpiredDate >= DateTime.UtcNow) &&
                !usedBatchIds.Contains(x.Id),
            orderBy: q => q
                .OrderBy(x => x.ExpiredDate)
                .ThenBy(x => x.StkNumber)
        );


        if (!partBatches.Any())
            throw new InvalidOperationException(
                $"Product with ID {productId} does not have any available part batches."
            );

        // 4. Siapkan penampung hasil
        var collectedMap = partIds.ToDictionary(id => id, _ => 0);
        var selectedPartBatches = new List<PartBatch>();

        // 5. Pilih batch sampai kebutuhan terpenuhi
        foreach (var batch in partBatches)
        {
            if (!requiredMap.ContainsKey(batch.PartId))
                continue;

            if (collectedMap[batch.PartId] >= requiredMap[batch.PartId])
                continue;

            collectedMap[batch.PartId] += batch.Quantity;
            selectedPartBatches.Add(batch);
        }

        // 6. Validasi stok mencukupi
        var notEnoughPartIds = requiredMap
            .Where(x => collectedMap[x.Key] < x.Value)
            .Select(x => x.Key)
            .ToList();

        if (notEnoughPartIds.Any())
            throw new InvalidOperationException(
                $"Product {product.Name} with ID {productId} does not have enough quantity for parts with IDs: {string.Join(", ", notEnoughPartIds)}"
            );

        var parts = await _partRepository.GetAllAsync(
            filter: x => partIds.Contains(x.Id),
            orderBy: q => q.OrderBy(x => x.Id)
        );


        var partMap = parts.ToDictionary(x => x.Id);

        var formattedResult = selectedPartBatches.Select(batch => new SelectedPartBatchDto
        {
            Id = batch.Id,
            ProductName = product.Name,
            PartCode = partMap[batch.PartId]?.Code ?? "Unknown",
            PartName = partMap[batch.PartId]?.Name ?? "Unknown",
            StkNumber = batch.StkNumber,
            Quantity = batch.Quantity,
            Status = batch.Status,
            MoistureProof = batch.MoistureProof,
            ReceivedDate = batch.ReceivedDate
        }).ToList();

        return formattedResult;
    }

    public async Task<List<SelectedPartBatchDto>> GetAvailableByPartIdAsync(int partId)
    {
        return await GetAvailableForOrderByPartIdAsync(partId);
    }

    public async Task<List<SelectedPartBatchDto>> GetAvailableForOrderByPartIdAsync(int partId)
    {
        var part = await _partRepository.GetByIdAsync(partId);
        if (part == null)
            throw new KeyNotFoundException($"Part with ID {partId} not found.");

        var usedBatchIds = (await _orderItemRepository.GetAllAsync(x => x.PartBatchId != 0))
            .Select(oi => oi.PartBatchId)
            .ToHashSet();

        var partBatches = await _repository.GetAllAsync(
            filter: x => x.PartId == partId
                         && (x.Status == "AVAILABLE" || x.Status == "Available")
                         && (x.ExpiredDate == null || x.ExpiredDate >= DateTime.UtcNow)
                         && !usedBatchIds.Contains(x.Id),
            orderBy: q => q.OrderBy(x => x.ReceivedDate).ThenBy(x => x.ExpiredDate).ThenBy(x => x.StkNumber)
        );

        return partBatches.Select(batch => new SelectedPartBatchDto
        {
            Id = batch.Id,
            ProductName = "-",
            PartCode = part.Code,
            PartName = part.Name,
            StkNumber = batch.StkNumber,
            Quantity = batch.Quantity,
            Status = batch.Status,
            MoistureProof = batch.MoistureProof,
            ReceivedDate = batch.ReceivedDate
        }).ToList();
    }

    public async Task<bool> IsWhAcceptanceByStkNumberAsync(string stkNumber)
    {
        var latestHistory = await _historyService.GetLatestByStkNumberAsync(stkNumber);

        var warehouse = await _areaRepository.GetByAsync(
            x => x.Name.ToUpper() == "WAREHOUSE");

        if (warehouse == null)
            throw new KeyNotFoundException("Warehouse area not found.");

        var isWhAcceptance =
            latestHistory.AreaId == warehouse.Id &&
            latestHistory.Action == PartBatchHistoryAction.Acceptance.ToString();

        if (!isWhAcceptance)
            throw new ArgumentException("The STK number is not in the Warehouse Acceptance area.");

        return true;
    }

    public async Task<PartBatchDto> GetByStkNumberAsync(string stkNumber)
    {
        var entity = await _repository.GetByAsync(
            x => x.StkNumber == stkNumber,
            includeProperties: "Part,Part.Supplier,Part.Customer,Part.PartLocations,Part.PartLocations.Location,Part.PartLocations.Location.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Maker,Supplier,PartHistories"
        );

        if (entity == null)
            throw new KeyNotFoundException($"PartBatch with STK Number {stkNumber} not found.");

        return PartBatchMapper.ToPartBatchDto(entity);
    }
}
