using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class MaterialFeedingService : IMaterialFeedingService
{
    private readonly IMaterialFeedingRepository _repository;
    private readonly IPartBatchRepository _partBatchRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderItemRepository _orderItemRepository;
    private readonly IUserRepository _userRepository;
    private readonly IGenericRepository<OrderParts> _orderPartRepository;
    private readonly AppDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPartHistoryService _partHistoryService;

    public MaterialFeedingService(
        IMaterialFeedingRepository repository,
        IPartBatchRepository partBatchRepository,
        IOrderRepository orderRepository,
        IOrderItemRepository orderItemRepository,
        IUserRepository userRepository,
        IGenericRepository<OrderParts> orderPartRepository,
        AppDbContext dbContext,
        ICurrentUserService currentUserService,
        IPartHistoryService partHistoryService
        )
    {
        _repository = repository;
        _partBatchRepository = partBatchRepository;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _userRepository = userRepository;
        _orderPartRepository = orderPartRepository;
        _dbContext = dbContext;
        _currentUserService = currentUserService;
        _partHistoryService = partHistoryService;
    }

    public async Task<PaginatedList<MaterialFeedingDto>> GetAllAsync(MaterialFeedingFilter filter)
    {
        DateTime? startDate = filter.StartDate?.ToDateTime(TimeOnly.MinValue);
        DateTime? endDate = filter.EndDate?.ToDateTime(TimeOnly.MaxValue);

        var data = await _repository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x =>
                (string.IsNullOrWhiteSpace(filter.Search) ||
                    (x.Order != null && (x.Order.OrderNumber.Contains(filter.Search) || x.Order.OrderPO!.PONumber.Contains(filter.Search))) ||
                    (x.Worker != null && x.Worker.Username.Contains(filter.Search)) ||
                    x.MaterialFeedingItems.Any(mfi =>
                        mfi.PartBatch != null && (
                            mfi.PartBatch.StkNumber.Contains(filter.Search) ||
                            (mfi.PartBatch.Part != null && (
                                mfi.PartBatch.Part.Code.Contains(filter.Search) ||
                                (mfi.PartBatch.Part.Name != null && mfi.PartBatch.Part.Name.Contains(filter.Search))
                            ))
                        ))) &&
                (startDate == null || x.ProcessedDate >= startDate.Value) &&
                (endDate == null || x.ProcessedDate <= endDate.Value) &&
                (!filter.PartBatchId.HasValue ||
                    x.MaterialFeedingItems.Any(mfi => mfi.PartBatchId == filter.PartBatchId)) &&
                (!filter.OrderId.HasValue || x.OrderId == filter.OrderId) &&
                (!filter.WorkerId.HasValue || x.WorkerId == filter.WorkerId),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Worker,Order,Order.Customer,Order.OrderPO,Order.Product,Order.PCBModel,Order.OrderItems,Order.OrderItems.Line,Order.OrderItems.Machine,MaterialFeedingItems,MaterialFeedingItems.PartBatch,MaterialFeedingItems.PartBatch.Part,MaterialFeedingItems.PartBatch.Part.Supplier,MaterialFeedingItems.PartBatch.Part.Customer,MaterialFeedingItems.PartBatch.Maker,MaterialFeedingItems.PartBatch.Supplier"
        );

        var dtoList = MaterialFeedingMapper.ToMaterialFeedingDtoList(data.Items);

        return new PaginatedList<MaterialFeedingDto>(
            dtoList,
            data.Page,
            data.Limit,
            data.TotalPages,
            data.Total
        );
    }

    public async Task<List<MaterialFeedingDto>> GetAllWithoutPagination(MaterialFeedingFilter filter)
    {
        DateTime? startDate = filter.StartDate?.ToDateTime(TimeOnly.MinValue);
        DateTime? endDate = filter.EndDate?.ToDateTime(TimeOnly.MaxValue);

        var data = await _repository.GetAllAsync(
            filter: x =>
                (string.IsNullOrWhiteSpace(filter.Search) ||
                    (x.Order != null && (x.Order.OrderNumber.Contains(filter.Search) || x.Order.OrderPO!.PONumber.Contains(filter.Search))) ||
                    (x.Worker != null && x.Worker.Username.Contains(filter.Search)) ||
                    x.MaterialFeedingItems.Any(mfi =>
                        mfi.PartBatch != null && (
                            mfi.PartBatch.StkNumber.Contains(filter.Search) ||
                            (mfi.PartBatch.Part != null && (
                                mfi.PartBatch.Part.Code.Contains(filter.Search) ||
                                (mfi.PartBatch.Part.Name != null && mfi.PartBatch.Part.Name.Contains(filter.Search))
                            ))
                        ))) &&
                (startDate == null || x.ProcessedDate >= startDate.Value) &&
                (endDate == null || x.ProcessedDate <= endDate.Value) &&
                (!filter.PartBatchId.HasValue ||
                    x.MaterialFeedingItems.Any(mfi => mfi.PartBatchId == filter.PartBatchId)) &&
                (!filter.OrderId.HasValue || x.OrderId == filter.OrderId) &&
                (!filter.WorkerId.HasValue || x.WorkerId == filter.WorkerId),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Worker,Order,Order.Customer,Order.OrderPO,Order.Product,Order.PCBModel,Order.OrderItems,Order.OrderItems.Line,Order.OrderItems.Machine,MaterialFeedingItems,MaterialFeedingItems.PartBatch,MaterialFeedingItems.PartBatch.Part,MaterialFeedingItems.PartBatch.Part.Supplier,MaterialFeedingItems.PartBatch.Part.Customer,MaterialFeedingItems.PartBatch.Maker,MaterialFeedingItems.PartBatch.Supplier"
        );
        return data.Adapt<List<MaterialFeedingDto>>();
    }

    public async Task<MaterialFeedingDto> GetByIdAsync(int id)
    {
        var entity = await _repository.GetByAsync(
            x => x.Id == id,
            includeProperties: "Worker,Order,Order.Customer,Order.OrderPO,Order.Product,Order.PCBModel,Order.OrderItems,Order.OrderItems.Line,Order.OrderItems.Machine,MaterialFeedingItems,MaterialFeedingItems.PartBatch,MaterialFeedingItems.PartBatch.Part,MaterialFeedingItems.PartBatch.Part.Supplier,MaterialFeedingItems.PartBatch.Part.Customer,MaterialFeedingItems.PartBatch.Maker,MaterialFeedingItems.PartBatch.Supplier"
        );

        if (entity == null)
            throw new KeyNotFoundException("MaterialFeeding not found.");

        return MaterialFeedingMapper.ToMaterialFeedingDto(entity);
    }

    public async Task<MaterialFeedingDto> CreateAsync(MaterialFeedingCreateDto dto)
    {
        using var logScope = _dbContext.ExcludeActivityLogs(
            typeof(MaterialFeedingItem), typeof(OrderPartStk), typeof(OrderParts), typeof(Order));

        var partBatchIds = dto.MaterialFeedingItems
             .Select(x => x.PartBatchId)
             .Distinct()
             .ToList();

        int workerId = _currentUserService.UserId;

        if (!partBatchIds.Any())
            throw new InvalidOperationException("MaterialFeedingItems cannot be empty.");

        if (!await _orderRepository.ExistsAsync(x => x.Id == dto.OrderId))
            throw new KeyNotFoundException($"Order with ID {dto.OrderId} not found.");

        var existing = await _repository.GetByAsync(
            x => x.OrderId == dto.OrderId,
            includeProperties: "MaterialFeedingItems");

        var existingPartBatchIds = existing?.MaterialFeedingItems
            .Select(x => x.PartBatchId)
            .ToHashSet() ?? [];
        var newPartBatchIds = partBatchIds
            .Where(id => !existingPartBatchIds.Contains(id))
            .ToList();

        if (newPartBatchIds.Count == 0)
        {
            existing!.ProcessedDate = dto.ProcessedDate;
            existing.WorkerId = workerId;
            existing.UpdatedAt = DateTime.UtcNow;
            await _repository.UpdateAsync(existing);
            return await GetByIdAsync(existing.Id);
        }

        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
        
            var lockedBatches = await _partBatchRepository.GetByIdsWithLockAsync(newPartBatchIds);
            if (lockedBatches.Count != newPartBatchIds.Count)
            {
                var missingId = newPartBatchIds.Except(lockedBatches.Select(x => x.Id)).First();
                throw new KeyNotFoundException($"PartBatch with ID {missingId} not found.");
            }

            foreach (var partBatch in lockedBatches)
            {
                if (string.Equals(partBatch.Status, "Used", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"PartBatch with ID {partBatch.Id} is already Used.");

                if (partBatch.ExpiredDate < dto.ProcessedDate)
                    throw new InvalidOperationException($"PartBatch with ID {partBatch.Id} is expired.");

                if (!await _partHistoryService.IsWarehouseStockInAsync(partBatch.StkNumber))
                {
                    throw new InvalidOperationException($"PartBatch STK '{partBatch.StkNumber}' must be in Warehouse area with StockIn action.");
                }
            }

            var orderParts = await _orderPartRepository.GetAllAsync(
                filter: op => op.OrderId == dto.OrderId);
                
            var orderPartByPartId = orderParts.ToDictionary(op => op.PartId);
            var unmatchedPartBatches = lockedBatches
                .Where(batch => !orderPartByPartId.ContainsKey(batch.PartId))
                .ToList();

            if (unmatchedPartBatches.Any())
            {
                throw new InvalidOperationException(
                    $"Part batches are not required by order: {string.Join(", ", unmatchedPartBatches.Select(batch => batch.StkNumber))}");
            }

            MaterialFeeding saved;
            if (existing == null)
            {
                saved = await _repository.AddAsync(new MaterialFeeding
                {
                    OrderId = dto.OrderId,
                    ProcessedDate = dto.ProcessedDate,
                    WorkerId = workerId,
                    MaterialFeedingItems = newPartBatchIds.Select(partBatchId => new MaterialFeedingItem
                    {
                        PartBatchId = partBatchId
                    }).ToList()
                });
            }
            else
            {
                existing.ProcessedDate = dto.ProcessedDate;
                existing.WorkerId = workerId;
                existing.UpdatedAt = DateTime.UtcNow;

                foreach (var partBatchId in newPartBatchIds)
                {
                    existing.MaterialFeedingItems.Add(new MaterialFeedingItem
                    {
                        MaterialFeedingId = existing.Id,
                        PartBatchId = partBatchId
                    });
                }

                saved = await _repository.UpdateAsync(existing);
            }

            _dbContext.OrderPartStks.AddRange(lockedBatches.Select(batch => new OrderPartStk
            {
                OrderPartId = orderPartByPartId[batch.PartId].Id,
                PartBatchId = batch.Id
            }));
            await _dbContext.SaveChangesAsync();

            foreach (var partBatch in lockedBatches)
            {
                partBatch.Status = "Used";
                await _partBatchRepository.UpdateAsync(partBatch);

                // Buat riwayat pergerakan PartHistory dengan Action StockOut
                var lastHistory = await _partHistoryService.GetLatestByStkNumberAsync(partBatch.StkNumber);
                await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
                {
                    StkNumber = partBatch.StkNumber,
                    Action = PartBatchHistoryAction.StockOut,
                    AreaId = lastHistory?.AreaId ?? 1,
                    Remark = $"Material Feeding for Order ID {dto.OrderId}"
                });
            }

            var order = await _orderRepository.GetByIdAsync(dto.OrderId);
            if (order != null)
            {
                // Recalculate deficit for each OrderPart based on fed STKs
                var batchQtyByPartId = lockedBatches
                    .GroupBy(batch => batch.PartId)
                    .ToDictionary(
                        group => group.Key,
                        group => group.Sum(batch => (long)batch.Quantity));

                foreach (var orderPart in orderParts)
                {
                    if (batchQtyByPartId.TryGetValue(orderPart.PartId, out var fedQty))
                    {
                        orderPart.Deficit = fedQty >= orderPart.Deficit
                            ? 0
                            : orderPart.Deficit - (int)fedQty;
                        await _orderPartRepository.UpdateAsync(orderPart);
                    }
                }

                // All deficits zero → MATERIAL_FEEDING, otherwise PARTIAL
                order.Status = orderParts.All(op => op.Deficit == 0)
                    ? OrderStatus.MaterialFeeding
                    : OrderStatus.Partial;
                order.UpdatedAt = DateTime.UtcNow;
                await _orderRepository.UpdateAsync(order);
            }

            await transaction.CommitAsync();
            return await GetByIdAsync(saved.Id);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<MaterialFeedingDto?> UpdateAsync(int id, MaterialFeedingUpdateDto dto)
    {
        using var logScope = _dbContext.ExcludeActivityLogs(
            typeof(MaterialFeedingItem), typeof(OrderPartStk), typeof(OrderParts), typeof(Order));

        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var existing = await _repository.GetByAsync(
                x => x.Id == id,
                includeProperties: "MaterialFeedingItems");
            if (existing == null) throw new KeyNotFoundException("MaterialFeeding not found.");

            if (!await _orderRepository.ExistsAsync(x => x.Id == dto.OrderId))
                throw new KeyNotFoundException($"Order with ID {dto.OrderId} not found.");

            if (!await _userRepository.ExistsAsync(x => x.Id == dto.WorkerId))
                throw new KeyNotFoundException($"Worker (User) with ID {dto.WorkerId} not found.");

            if (await _repository.ExistsAsync(x => x.OrderId == dto.OrderId && x.Id != id))
                throw new InvalidOperationException($"MaterialFeeding for Order ID {dto.OrderId} already exists.");

            var partBatchIds = dto.MaterialFeedingItems
                .Select(x => x.PartBatchId)
                .ToList();

            if (!partBatchIds.Any())
                throw new InvalidOperationException("MaterialFeedingItems cannot be empty.");

            var orderItems = await _orderItemRepository.GetAllAsync(x => x.OrderId == dto.OrderId);
            var orderItemPartBatchIds = orderItems
                .Select(x => x.PartBatchId)
                .ToList();

            if (!ArePartBatchListsEqual(partBatchIds, orderItemPartBatchIds))
                throw new InvalidOperationException("MaterialFeeding items must match Order items.");

            var lockedBatches = await _partBatchRepository.GetByIdsWithLockAsync(partBatchIds);
            var distinctIds = partBatchIds.Distinct().ToList();
            if (lockedBatches.Count != distinctIds.Count)
            {
                var missingId = distinctIds.Except(lockedBatches.Select(x => x.Id)).First();
                throw new KeyNotFoundException($"PartBatch with ID {missingId} not found.");
            }

            var existingItemPartBatchIds = existing.MaterialFeedingItems
                .Select(x => x.PartBatchId)
                .ToList();

            foreach (var partBatch in lockedBatches)
            {
                if (partBatch.ExpiredDate < dto.ProcessedDate)
                    throw new InvalidOperationException($"PartBatch with ID {partBatch.Id} is expired.");

                var isNewItem = !existingItemPartBatchIds.Contains(partBatch.Id);
                if (isNewItem && string.Equals(partBatch.Status, "Used", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"PartBatch with ID {partBatch.Id} is already Used.");
            }

            existing.OrderId = dto.OrderId;
            existing.ProcessedDate = dto.ProcessedDate;
            existing.WorkerId = dto.WorkerId;

            existing.MaterialFeedingItems.Clear();
            foreach (var partBatchId in partBatchIds)
            {
                existing.MaterialFeedingItems.Add(new MaterialFeedingItem
                {
                    MaterialFeedingId = existing.Id,
                    PartBatchId = partBatchId
                });
            }

            existing.UpdatedAt = DateTime.UtcNow;
            var updated = await _repository.UpdateAsync(existing);

            foreach (var partBatch in lockedBatches)
            {
                if (partBatch.Status != "USED")
                {
                    partBatch.Status = "USED";
                    await _partBatchRepository.UpdateAsync(partBatch);
                }
            }

            await transaction.CommitAsync();
            return await GetByIdAsync(updated.Id);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(int id)
    {
        using var logScope = _dbContext.ExcludeActivityLogs(
            typeof(MaterialFeedingItem), typeof(OrderPartStk), typeof(OrderParts), typeof(Order));

        var existing = await _repository.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("MaterialFeeding not found.");
        await _repository.DeleteAsync(existing);
    }

    private static bool ArePartBatchListsEqual(IEnumerable<int> first, IEnumerable<int> second)
    {
        var orderedFirst = first.OrderBy(x => x).ToList();
        var orderedSecond = second.OrderBy(x => x).ToList();

        if (orderedFirst.Count != orderedSecond.Count) return false;

        for (var i = 0; i < orderedFirst.Count; i++)
        {
            if (orderedFirst[i] != orderedSecond[i]) return false;
        }

        return true;
    }
}
