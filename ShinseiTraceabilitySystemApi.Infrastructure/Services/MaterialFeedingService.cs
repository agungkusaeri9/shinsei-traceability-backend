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
                    (x.Order != null && (x.Order.OrderNumber.Contains(filter.Search) || x.Order.OrderPoLot.OrderPO.PONumber.Contains(filter.Search))) ||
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
            includeProperties: "Worker,Order,Order.Customer,Order.OrderPoLot.OrderPO,Order.OrderPoLot.OrderLot,Order.OrderLotProduct.Product,Order.PCBModel,Order.OrderItems,Order.OrderItems.Line,Order.OrderItems.Machine,MaterialFeedingItems,MaterialFeedingItems.PartBatch,MaterialFeedingItems.PartBatch.Part,MaterialFeedingItems.PartBatch.Part.Supplier,MaterialFeedingItems.PartBatch.Part.Customer,MaterialFeedingItems.PartBatch.Maker,MaterialFeedingItems.PartBatch.Supplier"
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
                    (x.Order != null && (x.Order.OrderNumber.Contains(filter.Search) || x.Order.OrderPoLot.OrderPO.PONumber.Contains(filter.Search))) ||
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
            includeProperties: "Worker,Order,Order.Customer,Order.OrderPoLot.OrderPO,Order.OrderPoLot.OrderLot,Order.OrderLotProduct.Product,Order.PCBModel,Order.OrderItems,Order.OrderItems.Line,Order.OrderItems.Machine,MaterialFeedingItems,MaterialFeedingItems.PartBatch,MaterialFeedingItems.PartBatch.Part,MaterialFeedingItems.PartBatch.Part.Supplier,MaterialFeedingItems.PartBatch.Part.Customer,MaterialFeedingItems.PartBatch.Maker,MaterialFeedingItems.PartBatch.Supplier"
        );
        return MaterialFeedingMapper.ToMaterialFeedingDtoList(data);
    }

    public async Task<MaterialFeedingDto> GetByIdAsync(int id)
    {
        var entity = await _repository.GetByAsync(
            x => x.Id == id,
            includeProperties: "Worker,Order,Order.Customer,Order.OrderPoLot.OrderPO,Order.OrderPoLot.OrderLot,Order.OrderLotProduct.Product,Order.PCBModel,Order.OrderItems,Order.OrderItems.Line,Order.OrderItems.Machine,MaterialFeedingItems,MaterialFeedingItems.PartBatch,MaterialFeedingItems.PartBatch.Part,MaterialFeedingItems.PartBatch.Part.Supplier,MaterialFeedingItems.PartBatch.Part.Customer,MaterialFeedingItems.PartBatch.Maker,MaterialFeedingItems.PartBatch.Supplier"
        );

        if (entity == null)
            throw new KeyNotFoundException("MaterialFeeding not found.");

        return MaterialFeedingMapper.ToMaterialFeedingDto(entity);
    }

    public async Task<MaterialFeedingDto> CreateAsync(MaterialFeedingCreateDto dto)
    {
        var partBatchIds = GetPartBatchIds(dto.MaterialFeedingItems);
        if (!await _orderRepository.ExistsAsync(order => order.Id == dto.OrderId))
            throw new KeyNotFoundException($"Order with ID {dto.OrderId} not found.");

        var result = await CreateForOrdersAsync([dto.OrderId], dto.ProcessedDate, partBatchIds);
        return result.Single();
    }

    public async Task<List<MaterialFeedingDto>> CreateByOrderNumbersAsync(MaterialFeedingCreateByOrderNumbersDto dto)
    {
        var numbers = dto.OrderNumbers?.ToList() ?? [];
        if (numbers.Count == 0 || numbers.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("At least one order number is required, and order numbers cannot be blank.");
        numbers = numbers.Select(number => number.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var partBatchIds = GetPartBatchIds(dto.MaterialFeedingItems);

        var orders = (await _orderRepository.GetAllAsync(
            filter: order => numbers.Contains(order.OrderNumber))).ToList();
        if (orders.GroupBy(order => order.OrderNumber, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
            throw new InvalidOperationException("Multiple orders share an order number; resolve duplicate order numbers before feeding.");
        var byNumber = orders.ToDictionary(order => order.OrderNumber, StringComparer.OrdinalIgnoreCase);
        var missing = numbers.Where(number => !byNumber.ContainsKey(number)).ToList();
        if (missing.Count != 0)
            throw new KeyNotFoundException($"Orders not found: {string.Join(", ", missing)}.");

        return await CreateForOrdersAsync(
            numbers.Select(number => byNumber[number].Id).ToList(), dto.ProcessedDate, partBatchIds);
    }

    private async Task<List<MaterialFeedingDto>> CreateForOrdersAsync(
        List<int> orderIds, DateTime processedDate, List<int> partBatchIds)
    {
        using var logScope = _dbContext.ExcludeActivityLogs(
            typeof(MaterialFeedingItem), typeof(OrderPartStk), typeof(OrderParts), typeof(Order));
        var feedingIds = new List<int>();
        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var lockedOrders = await _orderRepository.GetByIdsWithLockAsync(orderIds.OrderBy(id => id).ToList());
            var missingIds = orderIds.Except(lockedOrders.Select(order => order.Id)).ToList();
            if (missingIds.Count != 0)
                throw new KeyNotFoundException($"Orders not found: {string.Join(", ", missingIds)}.");

            var feedings = new Dictionary<int, MaterialFeeding?>();
            foreach (var orderId in orderIds)
                feedings[orderId] = await _repository.GetByAsync(
                    feeding => feeding.OrderId == orderId, includeProperties: "MaterialFeedingItems");
            var existingBatchIds = feedings.Values.Where(feeding => feeding != null)
                .SelectMany(feeding => feeding!.MaterialFeedingItems)
                .Select(item => item.PartBatchId).ToHashSet();
            var newBatchIds = partBatchIds.Where(id => !existingBatchIds.Contains(id)).OrderBy(id => id).ToList();
            var lockedBatches = new List<PartBatch>();
            var requirements = new List<OrderParts>();
            var allocations = new List<FeedingAllocation>();

            if (newBatchIds.Count != 0)
            {
                lockedBatches = await _partBatchRepository.GetByIdsWithLockAsync(newBatchIds);
                var missingBatchIds = newBatchIds.Except(lockedBatches.Select(batch => batch.Id)).ToList();
                if (missingBatchIds.Count != 0)
                    throw new KeyNotFoundException($"PartBatch with ID {missingBatchIds[0]} not found.");
                foreach (var batch in lockedBatches)
                {
                    if (string.Equals(batch.Status, "Used", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException($"PartBatch with ID {batch.Id} is already Used.");
                    if (batch.ExpiredDate < processedDate)
                        throw new InvalidOperationException($"PartBatch with ID {batch.Id} is expired.");
                    if (batch.Quantity <= 0)
                        throw new InvalidOperationException($"PartBatch with ID {batch.Id} must have a positive quantity.");
                    if (!await _partHistoryService.IsWarehouseStockInAsync(batch.StkNumber))
                        throw new InvalidOperationException($"PartBatch STK '{batch.StkNumber}' must be in Warehouse area with StockIn action.");
                }

                requirements = (await _orderPartRepository.GetAllAsync(
                    filter: part => orderIds.Contains(part.OrderId), trackChanges: true)).ToList();
                var requiredPartIds = requirements.Select(part => part.PartId).ToHashSet();
                var unmatched = lockedBatches.Where(batch => !requiredPartIds.Contains(batch.PartId)).ToList();
                if (unmatched.Count != 0)
                    throw new InvalidOperationException($"Part batches are not required by order: {string.Join(", ", unmatched.Select(batch => batch.StkNumber))}");
                allocations = AllocateBatches(orderIds, requirements, lockedBatches);
            }

            foreach (var orderId in orderIds)
            {
                var feeding = feedings[orderId];
                var isNew = feeding == null;
                feeding ??= new MaterialFeeding { OrderId = orderId };
                feeding.ProcessedDate = processedDate;
                feeding.WorkerId = _currentUserService.UserId;
                feeding.UpdatedAt = DateTime.UtcNow;
                foreach (var allocation in allocations.Where(allocation => allocation.OrderId == orderId))
                {
                    feeding.MaterialFeedingItems.Add(new MaterialFeedingItem
                    {
                        MaterialFeedingId = feeding.Id,
                        PartBatchId = allocation.PartBatchId,
                        AllocatedQuantity = allocation.Quantity,
                        Surplus = allocation.Surplus
                    });
                }
                var saved = isNew ? await _repository.AddAsync(feeding) : await _repository.UpdateAsync(feeding);
                feedingIds.Add(saved.Id);
            }

            foreach (var batch in lockedBatches)
            {
                batch.Status = "Used";
                await _partBatchRepository.UpdateAsync(batch);
                var lastHistory = await _partHistoryService.GetLatestByStkNumberAsync(batch.StkNumber);
                var batchOrderIds = allocations.Where(allocation => allocation.PartBatchId == batch.Id)
                    .Select(allocation => allocation.OrderId);
                await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
                {
                    StkNumber = batch.StkNumber,
                    Action = PartBatchHistoryAction.StockOut,
                    AreaId = lastHistory?.AreaId ?? 1,
                    Remark = $"Material Feeding for Order IDs {string.Join(", ", batchOrderIds)}"
                });
            }

            var fedPartIds = lockedBatches.Select(batch => batch.PartId).ToHashSet();
            foreach (var requirement in requirements.Where(part => fedPartIds.Contains(part.PartId)))
                await _orderPartRepository.UpdateAsync(requirement);
            foreach (var order in lockedOrders)
            {
                var orderParts = requirements.Where(part => part.OrderId == order.Id).ToList();
                if (!orderParts.Any(part => fedPartIds.Contains(part.PartId))) continue;
                order.Status = orderParts.All(part => part.Deficit == 0)
                    ? OrderStatus.MaterialFeeding : OrderStatus.Partial;
                order.UpdatedAt = DateTime.UtcNow;
                await _orderRepository.UpdateAsync(order);
            }
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        var result = new List<MaterialFeedingDto>();
        foreach (var feedingId in feedingIds)
            result.Add(await GetByIdAsync(feedingId));
        return result;
    }

    private sealed record FeedingAllocation(int OrderId, int PartBatchId, int Quantity, int Surplus);

    private static List<FeedingAllocation> AllocateBatches(
        List<int> orderIds, List<OrderParts> requirements, List<PartBatch> batches)
    {
        var orderPositions = orderIds.Select((id, index) => (id, index)).ToDictionary(pair => pair.id, pair => pair.index);
        var requirementsByPart = requirements.OrderBy(part => orderPositions[part.OrderId]).ThenBy(part => part.Id)
            .GroupBy(part => part.PartId).ToDictionary(group => group.Key, group => group.ToList());
        var allocations = new List<FeedingAllocation>();
        foreach (var batch in batches.OrderBy(batch => batch.ReceivedDate).ThenBy(batch => batch.Id))
        {
            var remaining = batch.Quantity;
            var firstAllocationIndex = allocations.Count;
            var rows = requirementsByPart[batch.PartId];
            foreach (var orderRows in rows.GroupBy(part => part.OrderId))
            {
                var quantity = 0;
                foreach (var row in orderRows)
                {
                    if (row.Deficit <= 0 || remaining == 0) continue;
                    var allocated = Math.Min(remaining, row.Deficit);
                    row.Deficit -= allocated;
                    remaining -= allocated;
                    quantity += allocated;
                }
                if (quantity > 0)
                    allocations.Add(new FeedingAllocation(orderRows.Key, batch.Id, quantity, 0));
            }
            // Store surplus once, even when the entire batch exceeds the remaining requirements.
            if (allocations.Count == firstAllocationIndex)
                allocations.Add(new FeedingAllocation(rows.Last().OrderId, batch.Id, 0, remaining));
            else
                allocations[^1] = allocations[^1] with { Surplus = remaining };
        }
        return allocations;
    }

    private static List<int> GetPartBatchIds(IEnumerable<MaterialFeedingItemCreateDto>? items)
    {
        var requested = items?.ToList() ?? [];
        if (requested.Count == 0)
            throw new InvalidOperationException("MaterialFeedingItems cannot be empty.");
        if (requested.Any(item => item == null || item.PartBatchId <= 0))
            throw new ArgumentException("Every material feeding item must have a positive PartBatchId.");
        return requested.Select(item => item.PartBatchId).Distinct().ToList();
    }

    public async Task<MaterialFeedingDto?> UpdateAsync(int id, MaterialFeedingUpdateDto dto)
    {
        using var logScope = _dbContext.ExcludeActivityLogs(
            typeof(MaterialFeedingItem), typeof(OrderPartStk), typeof(OrderParts), typeof(Order));

        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var reference = await _repository.GetByIdAsync(id);
            if (reference == null) throw new KeyNotFoundException("MaterialFeeding not found.");
            await _orderRepository.GetByIdsWithLockAsync([reference.OrderId, dto.OrderId]);
            var existing = await _repository.GetByAsync(
                x => x.Id == id,
                includeProperties: "MaterialFeedingItems");
            if (existing == null) throw new KeyNotFoundException("MaterialFeeding not found.");
            EnsureLegacyFeedingCanBeChanged(existing);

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

        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var reference = await _repository.GetByIdAsync(id);
        if (reference == null) throw new KeyNotFoundException("MaterialFeeding not found.");
        await _orderRepository.GetByIdsWithLockAsync([reference.OrderId]);
        var existing = await _repository.GetByAsync(feeding => feeding.Id == id, "MaterialFeedingItems");
        if (existing == null) throw new KeyNotFoundException("MaterialFeeding not found.");
        EnsureLegacyFeedingCanBeChanged(existing);
        await _repository.DeleteAsync(existing);
        await transaction.CommitAsync();
    }

    private static void EnsureLegacyFeedingCanBeChanged(MaterialFeeding feeding)
    {
        if (feeding.MaterialFeedingItems.Any(item => item.AllocatedQuantity.HasValue || item.Surplus.HasValue))
            throw new InvalidOperationException("Allocation-aware material feedings cannot be replaced or deleted without an allocation reversal.");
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
