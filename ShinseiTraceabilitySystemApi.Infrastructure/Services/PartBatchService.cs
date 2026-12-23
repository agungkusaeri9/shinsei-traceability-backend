using System.Linq.Expressions;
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
    private readonly IAreaService _areaService;



    public PartBatchService(IPartBatchRepository repository, IPartRepository partRepository, IProductPartRepository productPartRepository, IProductRepository productRepository, IPartHistoryService historyService, IAreaRepository areaRepository, IAreaService areaService)
    {
        _repository = repository;
        _partRepository = partRepository;
        _productPartRepository = productPartRepository;
        _productRepository = productRepository;
        _historyService = historyService;
        _areaRepository = areaRepository;
        _areaService = areaService;
    }

    private const string PartBatchDetailIncludes =
        "Part,Part.Supplier,Part.Customer,Part.PartLocations,Part.PartLocations.Location,Part.PartLocations.Location.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Maker,Supplier,PartHistories,PartHistories.Area,WhStockIns,WhStockIns.Location,WhStockIns.Location.ParentLocation,WhStockIns.Location.ParentLocation.ParentLocation,WhStockIns.Location.ParentLocation.ParentLocation.ParentLocation";

    public async Task<PaginatedList<PartBatchDto>> GetAllAsync(PartBatchFilter filter)
    {
        var data = await _repository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: BuildListFilter(filter),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: PartBatchDetailIncludes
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
            filter: BuildListFilter(filter),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: PartBatchDetailIncludes
        );
        return PartBatchMapper.ToPartBatchDtoList(data);
    }

    private static Expression<Func<PartBatch, bool>> BuildListFilter(PartBatchFilter filter)
    {
        var search = filter.Search?.Trim();
        var area = filter.Area?.Trim().ToLower();
        var hasHistoryFilter = filter.AreaId.HasValue || !string.IsNullOrEmpty(area) || filter.Action.HasValue;

        return x =>
            (string.IsNullOrEmpty(search) || x.StkNumber.Contains(search)) &&
            (!hasHistoryFilter || x.PartHistories.Any(history =>
                !x.PartHistories.Any(newer => newer.Id > history.Id) &&
                (!filter.AreaId.HasValue || history.AreaId == filter.AreaId.Value) &&
                (string.IsNullOrEmpty(area) || (history.Area != null && history.Area.Name.ToLower() == area)) &&
                (!filter.Action.HasValue || history.Action == filter.Action.Value)));
    }

    public async Task<PartBatchDto> GetByIdAsync(int id)
    {
        var entity = await _repository.GetByAsync(
            x => x.Id == id,
            includeProperties: "Part,Part.Supplier,Part.Customer,Part.PartLocations,Part.PartLocations.Location,Part.PartLocations.Location.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Maker,Supplier,PartHistories,PartHistories.Area,WhStockIns,WhStockIns.Location,WhStockIns.Location.ParentLocation,WhStockIns.Location.ParentLocation.ParentLocation,WhStockIns.Location.ParentLocation.ParentLocation.ParentLocation"
        );

        if (entity == null)
            throw new KeyNotFoundException("PartBatch not found.");

        return PartBatchMapper.ToPartBatchDto(entity);
    }

    public async Task<PartBatchDto> CreateAsync(PartBatchCreateDto dto)
    {
        var entity = dto.Adapt<PartBatch>();
        entity.Status = "AVAILABLE";
        var result = await _repository.AddAsync(entity);
        return result.Adapt<PartBatchDto>();
    }

    public async Task<PartBatchDto?> UpdateAsync(int id, PartBatchUpdateDto dto)
    {
        var existing = await _repository.GetByAsync(
            x => x.Id == id,
            includeProperties: "Part,Part.Supplier,Part.Customer,Part.PartLocations,Part.PartLocations.Location,Part.PartLocations.Location.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Maker,Supplier,PartHistories,PartHistories.Area,WhStockIns,WhStockIns.Location,WhStockIns.Location.ParentLocation,WhStockIns.Location.ParentLocation.ParentLocation,WhStockIns.Location.ParentLocation.ParentLocation.ParentLocation");
        if (existing == null) throw new KeyNotFoundException("PartBatch not found.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updated = await _repository.UpdateAsync(existing);
        return PartBatchMapper.ToPartBatchDto(updated);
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
        var requiredMap = productParts.GroupBy(part => part.PartId).ToDictionary(
            group => group.Key,
            group => checked(group.Sum(part => (long)part.Quantity) * quantity)
        );

        var partIds = requiredMap.Keys.ToList();

        // 3. Ambil batch part yang available
        var rawBatches = await _repository.GetAllAsync(
            filter: x =>
                partIds.Contains(x.PartId) &&
                (x.Status == "AVAILABLE" || x.Status == "Available") &&
                (x.ExpiredDate == null || x.ExpiredDate >= DateTime.UtcNow),
            orderBy: q => q
                .OrderBy(x => x.ExpiredDate)
                .ThenBy(x => x.StkNumber),
            includeProperties: "PartHistories,PartHistories.Area"
        );

        // Filter batch yang history terakhirnya StockIn di Warehouse
        var partBatches = new List<PartBatch>();
        foreach (var batch in rawBatches)
        {
            var latestHistory = batch.PartHistories.OrderByDescending(x => x.Id).FirstOrDefault();
            if (latestHistory != null &&
                latestHistory.Action == PartBatchHistoryAction.StockIn &&
                await _areaService.IsWarehouseAreaAsync(latestHistory.Area?.Name))
            {
                partBatches.Add(batch);
            }
        }

        if (!partBatches.Any())
            throw new InvalidOperationException(
                $"Product with ID {productId} does not have any available part batches in warehouse."
            );

        // 4. Siapkan penampung hasil
        var collectedMap = partIds.ToDictionary(id => id, _ => 0L);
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
        var part = await _partRepository.GetByIdAsync(partId);
        if (part == null)
            throw new KeyNotFoundException($"Part with ID {partId} not found.");

        var rawBatches = await _repository.GetAllAsync(
            filter: x => x.PartId == partId
                         && (x.Status == "AVAILABLE" || x.Status == "Available")
                         && (x.ExpiredDate == null || x.ExpiredDate >= DateTime.UtcNow),
            orderBy: q => q.OrderBy(x => x.CreatedAt).ThenBy(x => x.ExpiredDate).ThenBy(x => x.StkNumber),
            includeProperties: "PartHistories,PartHistories.Area"
        );

        var availableBatches = new List<PartBatch>();
        foreach (var batch in rawBatches)
        {
            var latestHistory = batch.PartHistories.OrderByDescending(x => x.Id).FirstOrDefault();
            if (latestHistory != null &&
                latestHistory.Action == PartBatchHistoryAction.StockIn &&
                await _areaService.IsWarehouseAreaAsync(latestHistory.Area?.Name))
            {
                availableBatches.Add(batch);
            }
        }

        return availableBatches.Select(batch => new SelectedPartBatchDto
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
            includeProperties: "Part,Part.Supplier,Part.Customer,Part.PartLocations,Part.PartLocations.Location,Part.PartLocations.Location.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation,Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,Maker,Supplier,PartHistories,PartHistories.Area,WhStockIns,WhStockIns.Location,WhStockIns.Location.ParentLocation,WhStockIns.Location.ParentLocation.ParentLocation,WhStockIns.Location.ParentLocation.ParentLocation.ParentLocation"
        );

        if (entity == null)
            throw new KeyNotFoundException($"PartBatch with STK Number {stkNumber} not found.");

        return PartBatchMapper.ToPartBatchDto(entity);
    }

    public async Task<PaginatedList<StkTrackingItemDto>> GetStkTimelinesPaginatedAsync(StkTrackingTableFilter filter)
    {
        var search = filter.Search?.Trim().ToLower();
        var partBatches = await _repository.GetAllAsync(
            filter: pb => string.IsNullOrWhiteSpace(search) ||
                          pb.StkNumber.ToLower().Contains(search) ||
                          (pb.Part != null && pb.Part.Code.ToLower().Contains(search)) ||
                          (pb.Part != null && pb.Part.Name != null && pb.Part.Name.ToLower().Contains(search)) ||
                          (pb.Supplier != null && pb.Supplier.Name.ToLower().Contains(search)) ||
                          (pb.Part != null && pb.Part.Supplier != null && pb.Part.Supplier.Name.ToLower().Contains(search)) ||
                          (pb.Part != null && pb.Part.Customer != null && pb.Part.Customer.Name.ToLower().Contains(search)),
            orderBy: q => q.OrderByDescending(pb => pb.Id),
            includeProperties: "Part,Part.Supplier,Part.Customer,Supplier,PartAcceptance,PartHistories,PartHistories.Area"
        );

        var allItems = new List<StkTrackingItemDto>();
        foreach (var pb in partBatches)
        {
            var item = PartBatchMapper.ToStkTrackingItemDto(pb);
            if (!string.IsNullOrWhiteSpace(filter.Stage) && !string.Equals(filter.Stage, "All", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.Equals(item.CurrentStage, filter.Stage.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }
            allItems.Add(item);
        }

        int totalCount = allItems.Count;
        int page = filter.Page < 1 ? 1 : filter.Page;
        int limit = filter.Limit < 1 ? 10 : filter.Limit;
        int totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / limit));

        var pagedItems = allItems
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToList();

        return new PaginatedList<StkTrackingItemDto>(pagedItems, page, limit, totalPages, totalCount);
    }

    public async Task<StkTrackingItemDto?> GetStkTimelineByStkNumberAsync(string stkNumber)
    {
        var pb = await _repository.GetByAsync(
            x => x.StkNumber == stkNumber,
            includeProperties: "Part,Part.Supplier,Part.Customer,Supplier,PartAcceptance,PartHistories,PartHistories.Area"
        );

        if (pb == null) return null;
        return PartBatchMapper.ToStkTrackingItemDto(pb);
    }
}
