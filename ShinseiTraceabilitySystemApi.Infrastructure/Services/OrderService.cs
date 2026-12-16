using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ILineRepository _lineRepository;
        private readonly IMachineRepository _machineRepository;
        private readonly ICustomerRepository _customerRepository;
        private readonly IProductRepository _productRepository;
        private readonly IPartRepository _partRepository;
        private readonly IProductPartRepository _productPartRepository;
        private readonly IPCBModelRepository _pcbModelRepository;
        private readonly IPartBatchRepository _partBatchRepository;
        private readonly IAreaService _areaService;
        private readonly ILogger<OrderService> _logger;
        private readonly AppDbContext _dbContext;
        private readonly ICurrentUserService _currentUserService;
        private readonly IOrderLotService _orderLotService;
        private readonly IGenericRepository<OrderPO> _orderPORepository;
        private readonly IPartHistoryService _partHistoryService;

        public OrderService(
            IOrderRepository orderRepository,
            ILineRepository lineRepository,
            IMachineRepository machineRepository,
            ICustomerRepository customerRepository,
            IProductRepository productRepository,
            IPartRepository partRepository,
            IProductPartRepository productPartRepository,
            IPCBModelRepository pcbModelRepository,
            IPartBatchRepository partBatchRepository,
            IAreaService areaService,
            ILogger<OrderService> logger,
            AppDbContext dbContext,
            ICurrentUserService currentUserService,
            IOrderLotService orderLotService,
            IGenericRepository<OrderPO> orderPORepository,
            IPartHistoryService partHistoryService)
        {
            _orderRepository = orderRepository;
            _lineRepository = lineRepository;
            _machineRepository = machineRepository;
            _customerRepository = customerRepository;
            _productRepository = productRepository;
            _partRepository = partRepository;
            _productPartRepository = productPartRepository;
            _pcbModelRepository = pcbModelRepository;
            _partBatchRepository = partBatchRepository;
            _areaService = areaService;
            _logger = logger;
            _dbContext = dbContext;
            _currentUserService = currentUserService;
            _orderLotService = orderLotService;
            _orderPORepository = orderPORepository;
            _partHistoryService = partHistoryService;
        }

        private async Task<int> ResolveOrderPOIdAsync(string? poNumber)
        {
            if (string.IsNullOrWhiteSpace(poNumber))
                throw new InvalidOperationException("PONumber is required.");

            var existing = await _orderPORepository.GetByAsync(x => x.PONumber == poNumber);
            if (existing != null) return existing.Id;

            var created = await _orderPORepository.AddAsync(new OrderPO { PONumber = poNumber });
            return created.Id;
        }

        private async Task<int> ResolveOrderPoLotIdAsync(
            string? poNumber,
            string? lotNumber)
        {
            var orderPOId = await ResolveOrderPOIdAsync(poNumber);
            var orderLotId = await _orderLotService.ResolveOrderLotIdAsync(lotNumber);
            var existing = await _dbContext.OrderPoLots
                .FirstOrDefaultAsync(reference =>
                    reference.OrderPOId == orderPOId &&
                    reference.OrderLotId == orderLotId);

            if (existing != null) return existing.Id;

            var reference = new OrderPoLot
            {
                OrderPOId = orderPOId,
                OrderLotId = orderLotId
            };
            _dbContext.OrderPoLots.Add(reference);
            await _dbContext.SaveChangesAsync();
            return reference.Id;
        }

        private async Task<int> ResolveOrderLotProductIdAsync(int orderPoLotId, int productId, int? quantity)
        {
            var lotId = await _dbContext.OrderPoLots
                .Where(reference => reference.Id == orderPoLotId)
                .Select(reference => reference.OrderLotId)
                .SingleAsync();
            return await _orderLotService.ResolveOrderLotProductIdAsync(lotId, productId, quantity);
        }

        private async Task<bool> IsBatchInWarehouseAsync(PartBatch batch)
        {
            var latestHistory = await _dbContext.PartHistories
                .Include(ph => ph.Area)
                .Where(ph => ph.PartBatchId == batch.Id)
                .OrderByDescending(ph => ph.Id)
                .FirstOrDefaultAsync();

            return latestHistory != null &&
                   latestHistory.Action == PartBatchHistoryAction.StockIn &&
                   await _areaService.IsWarehouseAreaAsync(latestHistory.Area?.Name);
        }

        public async Task<PaginatedList<OrderSimpleDto>> GetAllAsync(OrderFilter filter)
        {
            var data = await _orderRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x => (string.IsNullOrEmpty(filter.Search) || x.OrderNumber.Contains(filter.Search) || x.OrderPoLot.OrderPO.PONumber.Contains(filter.Search)) &&
                             (!filter.CustomerId.HasValue || x.CustomerId == filter.CustomerId) &&
                             (string.IsNullOrEmpty(filter.OrderType) || x.OrderType == filter.OrderType) &&
                             (string.IsNullOrEmpty(filter.Status) || x.Status == filter.Status) &&
                             (!filter.ProductId.HasValue || (x.OrderLotProduct != null && x.OrderLotProduct.ProductId == filter.ProductId)) &&
                             (!filter.LineId.HasValue || x.OrderItems.Any(oi => oi.LineId == filter.LineId)) &&
                             (!filter.MachineId.HasValue || x.OrderItems.Any(oi => oi.MachineId == filter.MachineId)) &&
                             (!filter.DateFrom.HasValue || x.Date >= filter.DateFrom) &&
                             (!filter.DateTo.HasValue || x.Date <= filter.DateTo) &&
                             (string.IsNullOrEmpty(filter.PONumber) || x.OrderPoLot.OrderPO.PONumber.Contains(filter.PONumber)) &&
                             (string.IsNullOrEmpty(filter.OrderNumber) || x.OrderNumber.Contains(filter.OrderNumber)),
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                includeProperties: "Customer,OrderLotProduct.Product,OrderItems,UpdatedByUser,OrderPoLot.OrderLot,OrderPoLot.OrderPO"
            );
            var dtoList = OrderMapper.ToOrderSimpleDtoList(data.Items);
            return new PaginatedList<OrderSimpleDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<OrderSimpleDto>> GetAllWithoutPagination(OrderFilter filter)
        {
            var data = await _orderRepository.GetAllAsync(
                filter: x => (string.IsNullOrEmpty(filter.Search) || x.OrderNumber.Contains(filter.Search) || x.OrderPoLot.OrderPO.PONumber.Contains(filter.Search)) &&
                             (!filter.CustomerId.HasValue || x.CustomerId == filter.CustomerId) &&
                             (string.IsNullOrEmpty(filter.OrderType) || x.OrderType == filter.OrderType) &&
                             (string.IsNullOrEmpty(filter.Status) || x.Status == filter.Status) &&
                             (!filter.ProductId.HasValue || (x.OrderLotProduct != null && x.OrderLotProduct.ProductId == filter.ProductId)) &&
                             (!filter.LineId.HasValue || x.OrderItems.Any(oi => oi.LineId == filter.LineId)) &&
                             (!filter.MachineId.HasValue || x.OrderItems.Any(oi => oi.MachineId == filter.MachineId)) &&
                             (!filter.DateFrom.HasValue || x.Date >= filter.DateFrom) &&
                             (!filter.DateTo.HasValue || x.Date <= filter.DateTo) &&
                             (string.IsNullOrEmpty(filter.PONumber) || x.OrderPoLot.OrderPO.PONumber.Contains(filter.PONumber)) &&
                             (string.IsNullOrEmpty(filter.OrderNumber) || x.OrderNumber.Contains(filter.OrderNumber)),
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                includeProperties: "Customer,OrderLotProduct.Product,OrderItems,UpdatedByUser,OrderPoLot.OrderLot,OrderPoLot.OrderPO"
            );
            return OrderMapper.ToOrderSimpleDtoList(data);
        }

        private async Task ValidateOrder(OrderCreateDto dto)
        {
             if (await _orderRepository.ExistsAsync(x => x.OrderNumber == dto.OrderNumber))
                throw new InvalidOperationException("OrderNumber already exists.");

            if (!await _customerRepository.ExistsAsync(x => x.Id == dto.CustomerId))
                throw new InvalidOperationException("Customer not found.");

            // if (!await _pcbModelRepository.ExistsAsync(x => x.Id == dto.PCBModelId))
            //     throw new InvalidOperationException("PCBModel not found.");
        }

        private async Task ValidateOrderForUpdate(int id, OrderCreateDto dto)
        {
            if (await _orderRepository.ExistsAsync(x => x.OrderNumber == dto.OrderNumber && x.Id != id))
                throw new InvalidOperationException("OrderNumber already exists.");

            if (!await _customerRepository.ExistsAsync(x => x.Id == dto.CustomerId))
                throw new InvalidOperationException("Customer not found.");

            // if (!await _pcbModelRepository.ExistsAsync(x => x.Id == dto.PCBModelId))
            //     throw new InvalidOperationException("PCBModel not found.");
        }

        public async Task<OrderDto> CreateByPartAsync(OrderCreateByPartDto dto)
        {
            await ValidateOrder(dto);

            if (dto.OrderItems == null || dto.OrderItems.Count == 0)
                throw new InvalidOperationException("Order must have at least one OrderItem.");

            var partBatchIds = dto.OrderItems
                .Select(x => x.PartBatchId)
                .Distinct()
                .ToList();

            // Start database transaction
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try 
            {
                // Lock the part batches to prevent race conditions
                var existingPartBatches = await _partBatchRepository.GetByIdsWithLockAsync(partBatchIds);
                
                // Filter availability in memory after locking (AVAILABLE, not expired, and in warehouse)
                var validPartBatches = new List<PartBatch>();
                foreach (var b in existingPartBatches)
                {
                    if ((b.Status == "AVAILABLE" || b.Status == "Available") && (b.ExpiredDate == null || b.ExpiredDate >= DateTime.UtcNow))
                    {
                        if (await IsBatchInWarehouseAsync(b))
                        {
                            validPartBatches.Add(b);
                        }
                    }
                }

                var validPartBatchIds = validPartBatches.Select(x => x.Id).ToHashSet();

                var missingPartBatchIds = partBatchIds
                    .Where(id => !validPartBatchIds.Contains(id))
                    .ToList();

                if (missingPartBatchIds.Any())
                {
                    _logger.LogError("CreateByPartAsync failed. Missing or unavailable part batches: {MissingPartBatches}", string.Join(", ", missingPartBatchIds));
                    throw new InvalidOperationException(
                        $"Part batch not found or not available: {string.Join(", ", missingPartBatchIds)}"
                    );
                }

                var entity = dto.Adapt<Order>();
                entity.OrderType = "PART";
                entity.Status = OrderStatus.Created;
                entity.PCBModelId = (dto.PCBModelId.HasValue && dto.PCBModelId.Value > 0) ? dto.PCBModelId.Value : null;
                entity.CustomerId = (dto.CustomerId.HasValue && dto.CustomerId.Value > 0) ? dto.CustomerId.Value : null;
                entity.OrderPoLotId = await ResolveOrderPoLotIdAsync(dto.PONumber, dto.LotNumber);

                var partMap = validPartBatches.ToDictionary(x => x.Id);

                foreach (var item in entity.OrderItems)
                {
                    if (!partMap.TryGetValue(item.PartBatchId, out var part))
                        throw new InvalidOperationException($"Part not found: {item.PartBatchId}");
                }

                foreach (var batch in validPartBatches)
                {
                    batch.Status = "RESERVED";
                    batch.UpdatedAt = DateTime.UtcNow;
                }

                var result = await _orderRepository.AddAsync(entity);
                await transaction.CommitAsync();

                return await GetByIdAsync(result.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDto> CreateByPartRequirementAsync(OrderCreateByPartRequirementDto dto)
        {
            using var logScope = _dbContext.ExcludeActivityLogs(
                typeof(Order), typeof(OrderPO), typeof(OrderLot), typeof(OrderPoLot));

            if (await _orderRepository.ExistsAsync(x => x.OrderNumber == dto.OrderNumber))
                throw new InvalidOperationException("OrderNumber already exists.");

            if (!await _customerRepository.ExistsAsync(x => x.Id == dto.CustomerId))
                throw new InvalidOperationException("Customer not found.");

            if (!await _productRepository.ExistsAsync(x => x.Id == dto.ProductId))
                throw new InvalidOperationException("Product not found.");

            if (dto.Parts == null || dto.Parts.Count == 0)
                throw new InvalidOperationException("Order must have at least one part requirement.");

            var partIds = dto.Parts.Select(x => x.PartId).Distinct().ToList();
            var existingParts = await _partRepository.GetAllAsync(
                filter: x => partIds.Contains(x.Id),
                trackChanges: false);
            var existingPartIds = existingParts.Select(x => x.Id).ToHashSet();
            var missingPartIds = partIds.Where(id => !existingPartIds.Contains(id)).ToList();

            if (missingPartIds.Any())
                throw new KeyNotFoundException($"Parts not found: {string.Join(", ", missingPartIds)}.");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var orderPoLotId = await ResolveOrderPoLotIdAsync(dto.PONumber, dto.LotNumber);
                var order = new Order
                {
                    OrderPoLotId = orderPoLotId,
                    CustomerId = dto.CustomerId is > 0 ? dto.CustomerId : null,
                    OrderLotProductId = await ResolveOrderLotProductIdAsync(orderPoLotId, dto.ProductId, dto.LotQuantity),
                    PCBModelFace = dto.PCBModelFace,
                    OrderNumber = dto.OrderNumber,
                    Date = dto.Date,
                    OrderType = "PART",
                    Status = OrderStatus.Created,
                    OrderParts = dto.Parts
                        .GroupBy(x => new { x.PartId, x.LineId, x.MachineId })
                        .Select(group =>
                        {
                            var requiredQuantity = dto.LotQuantity;
                            return new OrderParts
                            {
                                PartId = group.Key.PartId,
                                PartCount = requiredQuantity,
                                Deficit = requiredQuantity,
                                LineId = group.Key.LineId is > 0 ? group.Key.LineId : null,
                                MachineId = group.Key.MachineId is > 0 ? group.Key.MachineId : null
                            };
                        })
                        .ToList()
                };

                var result = await _orderRepository.AddAsync(order);
                await transaction.CommitAsync();

                return await GetByIdAsync(result.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDto> UpdateByPartAsync(int id, OrderUpdateByPartDto dto)
        {
            await ValidateOrderForUpdate(id, dto);

            if (dto.OrderItems == null || dto.OrderItems.Count == 0)
                throw new InvalidOperationException("Order must have at least one OrderItem.");

            var existingOrder = await _orderRepository.GetByAsync(
                x => x.Id == id,
                includeProperties: "OrderItems,MaterialFeedings");

            if (existingOrder == null)
                throw new KeyNotFoundException("Order not found.");

            if (existingOrder.MaterialFeedings.Any())
                throw new InvalidOperationException("Order with material feeding cannot be updated.");

            var partBatchIds = dto.OrderItems
                .Select(x => x.PartBatchId)
                .Distinct()
                .ToList();

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var previousBatchIds = existingOrder.OrderItems
                    .Select(x => x.PartBatchId)
                    .Distinct()
                    .ToList();

                if (previousBatchIds.Any())
                {
                    var previousBatches = await _partBatchRepository.GetByIdsWithLockAsync(previousBatchIds);
                    foreach (var batch in previousBatches)
                    {
                        if (batch.Status == "RESERVED")
                        {
                            batch.Status = "AVAILABLE";
                            batch.UpdatedAt = DateTime.UtcNow;
                        }
                    }
                }

                var existingPartBatches = await _partBatchRepository.GetByIdsWithLockAsync(partBatchIds);

                var validPartBatches = new List<PartBatch>();
                foreach (var b in existingPartBatches)
                {
                    if ((b.Status == "AVAILABLE" || b.Status == "Available") && (b.ExpiredDate == null || b.ExpiredDate >= DateTime.UtcNow))
                    {
                        if (await IsBatchInWarehouseAsync(b))
                        {
                            validPartBatches.Add(b);
                        }
                    }
                }

                var validPartBatchIds = validPartBatches.Select(x => x.Id).ToHashSet();

                var missingPartBatchIds = partBatchIds
                    .Where(partBatchId => !validPartBatchIds.Contains(partBatchId))
                    .ToList();

                if (missingPartBatchIds.Any())
                {
                    _logger.LogError("UpdateByPartAsync failed. Missing or unavailable part batches: {MissingPartBatches}", string.Join(", ", missingPartBatchIds));
                    throw new InvalidOperationException(
                        $"Part batch not found or not available: {string.Join(", ", missingPartBatchIds)}"
                    );
                }

                existingOrder.CustomerId = (dto.CustomerId.HasValue && dto.CustomerId.Value > 0) ? dto.CustomerId.Value : null;
                existingOrder.PCBModelId = (dto.PCBModelId.HasValue && dto.PCBModelId.Value > 0) ? dto.PCBModelId.Value : null;
                existingOrder.PCBModelFace = dto.PCBModelFace;
                existingOrder.OrderNumber = dto.OrderNumber;
                existingOrder.OrderPoLotId = await ResolveOrderPoLotIdAsync(dto.PONumber, dto.LotNumber);
                existingOrder.Date = dto.Date;
                existingOrder.OrderLotProductId = null;
                existingOrder.OrderLotProduct = null;
                existingOrder.OrderType = "PART";
                existingOrder.UpdatedAt = DateTime.UtcNow;

                existingOrder.OrderItems.Clear();

                var partMap = validPartBatches.ToDictionary(x => x.Id);

                foreach (var itemDto in dto.OrderItems)
                {
                    if (!partMap.TryGetValue(itemDto.PartBatchId, out var batch))
                        throw new InvalidOperationException($"Part not found: {itemDto.PartBatchId}");

                    var orderItem = new OrderItem
                    {
                        PartBatchId = batch.Id,
                        LineId = itemDto.LineId,
                        MachineId = itemDto.MachineId
                    };

                    existingOrder.OrderItems.Add(orderItem);
                }

                foreach (var batch in validPartBatches)
                {
                    batch.Status = "RESERVED";
                    batch.UpdatedAt = DateTime.UtcNow;
                }

                var updated = await _orderRepository.UpdateAsync(existingOrder);
                await transaction.CommitAsync();

                return await GetByIdAsync(updated.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDto> CreateByProductAsync(OrderCreateByProductDto dto)
        {
            await ValidateOrder(dto);

            Product? product = null;
            if (dto.ProductId.HasValue && dto.ProductId.Value > 0)
            {
                product = await _productRepository.GetByAsync(x => x.Id == dto.ProductId);
            }
            else if (!string.IsNullOrEmpty(dto.ProductCode))
            {
                product = await _productRepository.GetByAsync(x => x.Code == dto.ProductCode);
            }

            if (product == null)
                throw new InvalidOperationException($"Product not found (Id: {dto.ProductId}, Code: {dto.ProductCode}).");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                // 1. Ambil kebutuhan part per model
                var productParts = await _productPartRepository.GetAllAsync(
                    filter: x => x.ProductId == product.Id,
                    orderBy: q => q.OrderBy(x => x.Id),
                    trackChanges: false
                );

                if (!productParts.Any())
                    throw new KeyNotFoundException(
                        $"Product with ID {product.Id} does not have any parts."
                    );

                // 2. Hitung total kebutuhan per part
                var requiredMap = productParts.ToDictionary(
                    x => x.PartId,
                    x => x.Quantity * (dto.LotQuantity ?? 0)
                );

                var partIds = requiredMap.Keys.ToList();

                // 3. Ambil candidate batch part yang disediakan di request payload
                var stkNumbers = dto.OrderItems
                    .Select(x => x.StkNumber)
                    .Where(stk => !string.IsNullOrWhiteSpace(stk))
                    .Distinct()
                    .ToList();

                if (!stkNumbers.Any())
                    throw new InvalidOperationException("Order must have at least one valid STK number.");

                var candidateBatches = await _partBatchRepository.GetAllAsync(
                    filter: x => stkNumbers.Contains(x.StkNumber) && x.Status == "AVAILABLE",
                    orderBy: q => q.OrderBy(x => x.StkNumber),
                    trackChanges: false
                );

                var foundStkNumbers = candidateBatches.Select(x => x.StkNumber).ToHashSet();
                var missingStks = stkNumbers.Where(stk => !foundStkNumbers.Contains(stk)).ToList();
                if (missingStks.Any())
                {
                    throw new InvalidOperationException($"The following STK numbers are not found or not available: {string.Join(", ", missingStks)}");
                }

                var candidateIds = candidateBatches.Select(x => x.Id).Distinct().ToList();

                // 4. Lock batch (Pessimistic Lock)
                var lockedBatches = await _partBatchRepository.GetByIdsWithLockAsync(candidateIds);

                // 5. Re-filter setelah lock (untuk memastikan status masih AVAILABLE dan berada di warehouse)
                var partBatches = new List<PartBatch>();
                foreach (var b in lockedBatches)
                {
                    if ((b.Status == "AVAILABLE" || b.Status == "Available") && (b.ExpiredDate == null || b.ExpiredDate >= DateTime.UtcNow))
                    {
                        if (await IsBatchInWarehouseAsync(b))
                        {
                            partBatches.Add(b);
                        }
                    }
                }

                var validLockedStks = partBatches.Select(x => x.StkNumber).ToHashSet();
                var missingLockedStks = stkNumbers.Where(stk => !validLockedStks.Contains(stk)).ToList();
                if (missingLockedStks.Any())
                {
                    throw new InvalidOperationException($"Part batch STK not available after locking: {string.Join(", ", missingLockedStks)}");
                }

                // 6. Validasi bahwa partBatch yang di-scan sesuai dengan part yang dibutuhkan oleh product
                foreach (var batch in partBatches)
                {
                    if (!partIds.Contains(batch.PartId))
                    {
                        throw new InvalidOperationException($"STK {batch.StkNumber} is for Part ID {batch.PartId}, which is not required for this product.");
                    }
                }

                // 7. Penampung hasil
                var collectedMap = partIds.ToDictionary(id => id, _ => 0);
                var selectedPartBatches = new List<PartBatch>();

                foreach (var batch in partBatches)
                {
                    collectedMap[batch.PartId] += batch.Quantity;

                    batch.Status = "RESERVED";
                    batch.UpdatedAt = DateTime.UtcNow;

                    selectedPartBatches.Add(batch);
                }

                // 8. Validasi stok cukup
                var notEnoughPartIds = requiredMap
                    .Where(x => collectedMap[x.Key] < x.Value)
                    .Select(x => x.Key)
                    .ToList();

                if (notEnoughPartIds.Any())
                    throw new InvalidOperationException(
                        $"Not enough quantity for parts with IDs: {string.Join(", ", notEnoughPartIds)}"
                    );

                // 9. Buat Order
                var orderPoLotId = await ResolveOrderPoLotIdAsync(dto.PONumber, dto.LotNumber);
                var orderLotProductId = await ResolveOrderLotProductIdAsync(orderPoLotId, product.Id, dto.LotQuantity);
                var order = new Order
                {
                    OrderPoLotId = orderPoLotId,
                    CustomerId = (dto.CustomerId.HasValue && dto.CustomerId.Value > 0) ? dto.CustomerId.Value : product.CustomerId,
                    PCBModelId = (dto.PCBModelId.HasValue && dto.PCBModelId.Value > 0) ? dto.PCBModelId.Value : null,
                    PCBModelFace = dto.PCBModelFace,
                    OrderNumber = dto.OrderNumber,
                    Date = dto.Date,
                    OrderLotProductId = orderLotProductId,
                    OrderType = "PRODUCT",
                    Status = OrderStatus.Created,
                    OrderItems = new List<OrderItem>()
                };

                var stkLineMachineMap = (dto.OrderItems ?? new List<OrderItemCreateByStkDto>())
                    .Where(x => !string.IsNullOrWhiteSpace(x.StkNumber))
                    .GroupBy(x => x.StkNumber)
                    .ToDictionary(g => g.Key, g => (LineId: g.First().LineId, MachineId: g.First().MachineId));

                foreach (var batch in selectedPartBatches)
                {
                    stkLineMachineMap.TryGetValue(batch.StkNumber, out var lineMachine);
                    order.OrderItems.Add(new OrderItem
                    {
                        PartBatchId = batch.Id,
                        LineId = (lineMachine.LineId.HasValue && lineMachine.LineId.Value > 0) ? lineMachine.LineId.Value : null,
                        MachineId = (lineMachine.MachineId.HasValue && lineMachine.MachineId.Value > 0) ? lineMachine.MachineId.Value : null
                    });
                }

                await _orderRepository.AddAsync(order);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(order.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateByProductAsync failed for ProductId: {ProductId}, Code: {ProductCode}", dto.ProductId, dto.ProductCode);
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDto> CreateByProductWithPartsAsync(OrderCreateByProductWithPartsDto dto)
        {
            if (dto.Parts == null || dto.Parts.Count == 0)
                throw new ArgumentException("Order must have at least one part requirement.");

            if (dto.Parts.Any(part => part == null || part.PartId <= 0 || part.Quantity <= 0))
                throw new ArgumentException("Each part requirement must have a positive PartId and Quantity.");

            if (dto.Parts.Select(part => part.PartId).Distinct().Count() != dto.Parts.Count)
                throw new ArgumentException("Part requirements must not contain duplicate PartIds.");

            await ValidateOrder(dto);

            Product? product = null;
            if (dto.ProductId.HasValue && dto.ProductId.Value > 0)
            {
                product = await _productRepository.GetByAsync(x => x.Id == dto.ProductId);
            }
            else if (!string.IsNullOrEmpty(dto.ProductCode))
            {
                product = await _productRepository.GetByAsync(x => x.Code == dto.ProductCode);
            }

            if (product == null)
                throw new InvalidOperationException($"Product not found (Id: {dto.ProductId}, Code: {dto.ProductCode}).");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                // 1. Ambil kebutuhan part per model (BOM)
                var productParts = await _productPartRepository.GetAllAsync(
                    filter: x => x.ProductId == product.Id,
                    orderBy: q => q.OrderBy(x => x.Id),
                    trackChanges: false
                );

                if (!productParts.Any())
                    throw new KeyNotFoundException(
                        $"Product with ID {product.Id} does not have any parts."
                    );

                var productPartById = productParts.ToDictionary(part => part.PartId);
                var invalidPartIds = dto.Parts
                    .Where(part => !productPartById.ContainsKey(part.PartId))
                    .Select(part => part.PartId)
                    .ToList();

                if (invalidPartIds.Count > 0)
                    throw new ArgumentException(
                        $"Parts do not belong to product {product.Id}: {string.Join(", ", invalidPartIds)}.");

                // 3. Buat Order (tanpa OrderItems, tanpa validasi STK)
                var orderPoLotId = await ResolveOrderPoLotIdAsync(dto.PONumber, dto.LotNumber);
                var orderLotProductId = await ResolveOrderLotProductIdAsync(orderPoLotId, product.Id, dto.LotQuantity);
                var order = new Order
                {
                    OrderPoLotId = orderPoLotId,
                    CustomerId = (dto.CustomerId.HasValue && dto.CustomerId.Value > 0) ? dto.CustomerId.Value : product.CustomerId,
                    PCBModelId = (dto.PCBModelId.HasValue && dto.PCBModelId.Value > 0) ? dto.PCBModelId.Value : null,
                    PCBModelFace = dto.PCBModelFace,
                    OrderNumber = dto.OrderNumber,
                    Date = dto.Date,
                    OrderLotProductId = orderLotProductId,
                    OrderType = "PRODUCT",
                    Status = OrderStatus.Created,
                    OrderItems = new List<OrderItem>(),
                    OrderParts = new List<OrderParts>()
                };

                // 4. Simpan kebutuhan part ke OrderParts (Deficit = PartCount saat pertama dibuat)
                foreach (var requestedPart in dto.Parts)
                {
                    var productPart = productPartById[requestedPart.PartId];
                    order.OrderParts.Add(new OrderParts
                    {
                        OrderId = order.Id,
                        PartId = requestedPart.PartId,
                        PartCount = requestedPart.Quantity,
                        Deficit = requestedPart.Quantity,
                        LineId = productPart.LineId,
                        MachineId = productPart.MachineId
                    });
                }

                await _orderRepository.AddAsync(order);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(order.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateByProductWithPartsAsync failed for ProductId: {ProductId}, Code: {ProductCode}", dto.ProductId, dto.ProductCode);
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDto> UpdateByProductAsync(int id, OrderUpdateByProductDto dto)
        {
            await ValidateOrderForUpdate(id, dto);

            var product = await _productRepository.GetByAsync(x => x.Id == dto.ProductId);

            if (product == null)
                throw new InvalidOperationException($"Product with ID {dto.ProductId} not found.");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                var existingOrder = await _orderRepository.GetByAsync(
                    x => x.Id == id,
                    includeProperties: "OrderItems,MaterialFeedings");

                if (existingOrder == null)
                    throw new KeyNotFoundException("Order not found.");

                if (existingOrder.MaterialFeedings.Any())
                    throw new InvalidOperationException("Order with material feeding cannot be updated.");

                var previousBatchIds = existingOrder.OrderItems
                    .Select(x => x.PartBatchId)
                    .Distinct()
                    .ToList();

                if (previousBatchIds.Any())
                {
                    var previousBatches = await _partBatchRepository.GetByIdsWithLockAsync(previousBatchIds);

                    foreach (var batch in previousBatches)
                    {
                        if (batch.Status == "RESERVED")
                        {
                            batch.Status = "AVAILABLE";
                            batch.UpdatedAt = DateTime.UtcNow;
                        }
                    }
                }

                var productParts = await _productPartRepository.GetAllAsync(
                    filter: x => x.ProductId == dto.ProductId,
                    orderBy: q => q.OrderBy(x => x.Id),
                    trackChanges: false
                );

                if (!productParts.Any())
                    throw new KeyNotFoundException(
                        $"Product with ID {dto.ProductId} does not have any parts."
                    );

                var requiredMap = productParts.ToDictionary(
                    x => x.PartId,
                    x => x.Quantity * dto.LotQuantity
                );

                var partIds = requiredMap.Keys.ToList();

                var stkNumbers = dto.OrderItems
                    .Select(x => x.StkNumber)
                    .Where(stk => !string.IsNullOrWhiteSpace(stk))
                    .Distinct()
                    .ToList();

                if (!stkNumbers.Any())
                    throw new InvalidOperationException("Order must have at least one valid STK number.");

                var candidateBatches = await _partBatchRepository.GetAllAsync(
                    filter: x => stkNumbers.Contains(x.StkNumber) && x.Status == "AVAILABLE",
                    orderBy: q => q.OrderBy(x => x.StkNumber),
                    trackChanges: false
                );

                var foundStkNumbers = candidateBatches.Select(x => x.StkNumber).ToHashSet();
                var missingStks = stkNumbers.Where(stk => !foundStkNumbers.Contains(stk)).ToList();
                if (missingStks.Any())
                {
                    throw new InvalidOperationException($"The following STK numbers are not found or not available: {string.Join(", ", missingStks)}");
                }

                var candidateIds = candidateBatches.Select(x => x.Id).Distinct().ToList();

                var lockedBatches = await _partBatchRepository.GetByIdsWithLockAsync(candidateIds);

                var partBatches = new List<PartBatch>();
                foreach (var b in lockedBatches)
                {
                    if ((b.Status == "AVAILABLE" || b.Status == "Available") && (b.ExpiredDate == null || b.ExpiredDate >= DateTime.UtcNow))
                    {
                        if (await IsBatchInWarehouseAsync(b))
                        {
                            partBatches.Add(b);
                        }
                    }
                }

                var validLockedStks = partBatches.Select(x => x.StkNumber).ToHashSet();
                var missingLockedStks = stkNumbers.Where(stk => !validLockedStks.Contains(stk)).ToList();
                if (missingLockedStks.Any())
                {
                    throw new InvalidOperationException($"Part batch STK not available after locking: {string.Join(", ", missingLockedStks)}");
                }

                foreach (var batch in partBatches)
                {
                    if (!partIds.Contains(batch.PartId))
                    {
                        throw new InvalidOperationException($"STK {batch.StkNumber} is for Part ID {batch.PartId}, which is not required for this product.");
                    }
                }

                var collectedMap = partIds.ToDictionary(id => id, _ => 0);
                var selectedPartBatches = new List<PartBatch>();

                foreach (var batch in partBatches)
                {
                    collectedMap[batch.PartId] += batch.Quantity;

                    batch.Status = "RESERVED";
                    batch.UpdatedAt = DateTime.UtcNow;

                    selectedPartBatches.Add(batch);
                }

                var notEnoughPartIds = requiredMap
                    .Where(x => collectedMap[x.Key] < x.Value)
                    .Select(x => x.Key)
                    .ToList();

                if (notEnoughPartIds.Any())
                    throw new InvalidOperationException(
                        $"Not enough quantity for parts with IDs: {string.Join(", ", notEnoughPartIds)}"
                    );

                existingOrder.CustomerId = (dto.CustomerId.HasValue && dto.CustomerId.Value > 0) ? dto.CustomerId.Value : product.CustomerId;
                existingOrder.PCBModelId = (dto.PCBModelId.HasValue && dto.PCBModelId.Value > 0) ? dto.PCBModelId.Value : null;
                existingOrder.PCBModelFace = dto.PCBModelFace;
                existingOrder.OrderNumber = dto.OrderNumber;
                existingOrder.OrderPoLotId = await ResolveOrderPoLotIdAsync(dto.PONumber, dto.LotNumber);
                existingOrder.OrderLotProductId = await ResolveOrderLotProductIdAsync(
                    existingOrder.OrderPoLotId, dto.ProductId!.Value, dto.LotQuantity);
                existingOrder.Date = dto.Date;
                existingOrder.OrderType = "PRODUCT";
                existingOrder.UpdatedAt = DateTime.UtcNow;

                existingOrder.OrderItems.Clear();

                var stkLineMachineMap = (dto.OrderItems ?? new List<OrderItemCreateByStkDto>())
                    .Where(x => !string.IsNullOrWhiteSpace(x.StkNumber))
                    .GroupBy(x => x.StkNumber)
                    .ToDictionary(g => g.Key, g => (LineId: g.First().LineId, MachineId: g.First().MachineId));

                foreach (var batch in selectedPartBatches)
                {
                    stkLineMachineMap.TryGetValue(batch.StkNumber, out var lineMachine);
                    existingOrder.OrderItems.Add(new OrderItem
                    {
                        PartBatchId = batch.Id,
                        LineId = (lineMachine.LineId.HasValue && lineMachine.LineId.Value > 0) ? lineMachine.LineId.Value : null,
                        MachineId = (lineMachine.MachineId.HasValue && lineMachine.MachineId.Value > 0) ? lineMachine.MachineId.Value : null
                    });
                }

                var updated = await _orderRepository.UpdateAsync(existingOrder);
                await transaction.CommitAsync();

                return await GetByIdAsync(updated.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UpdateByProductAsync failed for ProductId: {ProductId}", dto.ProductId);
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDto> GetByIdAsync(int id)
        {
            var entity = await _orderRepository.GetByAsync(
                x => x.Id == id,
                includeProperties: "Customer,OrderLotProduct.Product,OrderItems,OrderItems.PartBatch,OrderItems.PartBatch.Part,OrderItems.PartBatch.Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,OrderItems.PartBatch.Maker,OrderItems.PartBatch.Supplier,OrderItems.Line,OrderItems.Machine,MaterialFeedings,OrderPoLot.OrderLot,OrderPoLot.OrderPO,OrderParts,OrderParts.Part"
            );
            if (entity == null) throw new KeyNotFoundException("Order not found.");

            var dto = OrderMapper.ToOrderDto(entity);
            await PopulatePartAvailabilityAsync(dto.AvailableParts, dto.MissingParts, entity.OrderParts);
            return dto;
        }

        public async Task<OrderDto> GetByOrderNumberAsync(string orderNumber)
        {
            var entity = await _orderRepository.GetByAsync(
                x => x.OrderNumber == orderNumber,
                includeProperties: "Customer,OrderLotProduct.Product,OrderItems,OrderItems.PartBatch,OrderItems.PartBatch.Part,OrderItems.PartBatch.Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,OrderItems.PartBatch.Maker,OrderItems.PartBatch.Supplier,OrderItems.Line,OrderItems.Machine,MaterialFeedings,OrderPoLot.OrderLot,OrderPoLot.OrderPO,OrderParts,OrderParts.Part"
            );
            if (entity == null) throw new KeyNotFoundException("Order not found.");

            var dto = OrderMapper.ToOrderDto(entity);
            await PopulatePartAvailabilityAsync(dto.AvailableParts, dto.MissingParts, entity.OrderParts);
            return dto;
        }

        public async Task<OrderCombinedRequirementsDto> GetByLotNumbersAsync(IEnumerable<string> lotNumbers)
        {
            var requestedLotNumbers = lotNumbers?.ToList() ?? [];
            if (requestedLotNumbers.Count == 0)
                throw new ArgumentException("At least one lot number is required.");
            if (requestedLotNumbers.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Lot numbers cannot be blank.");

            requestedLotNumbers = requestedLotNumbers
                .Select(number => number.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var orders = (await _orderRepository.GetAllAsync(
                filter: order => order.OrderPoLot != null &&
                    order.OrderPoLot.OrderLot != null &&
                    requestedLotNumbers.Contains(order.OrderPoLot.OrderLot.LotNumber),
                includeProperties: "Customer,OrderLotProduct.Product,OrderPoLot.OrderLot,OrderPoLot.OrderPO,OrderItems,UpdatedByUser,OrderParts.Part,MaterialFeedings.MaterialFeedingItems.PartBatch.Part"))
                .ToList();
            if (orders.GroupBy(order => order.OrderNumber, StringComparer.OrdinalIgnoreCase)
                .Any(group => group.Count() > 1))
                throw new InvalidOperationException("Multiple orders share an order number; resolve duplicate order numbers before combining requirements.");

            var ordersByLot = orders.ToLookup(
                order => order.OrderPoLot.OrderLot.LotNumber, StringComparer.OrdinalIgnoreCase);
            var missingLotNumbers = requestedLotNumbers.Where(number => !ordersByLot.Contains(number)).ToList();
            if (missingLotNumbers.Count != 0)
                throw new KeyNotFoundException($"No orders found for lots: {string.Join(", ", missingLotNumbers)}.");

            var selectedOrders = requestedLotNumbers
                .SelectMany(number => ordersByLot[number].OrderBy(order => order.Id))
                .ToList();
            var result = new OrderCombinedRequirementsDto
            {
                Orders = selectedOrders.Select(order =>
                {
                    var summary = OrderMapper.ToOrderSimpleDto(order).Adapt<OrderCombinedOrderDto>();
                    summary.FinishParts = order.MaterialFeedings
                        .SelectMany(feeding => feeding.MaterialFeedingItems)
                        .DistinctBy(item => item.PartBatchId)
                        .Select(item => new OrderPartDto
                        {
                            PartId = item.PartBatchId,
                            StkNumber = item.PartBatch?.StkNumber,
                            PartNumber = item.PartBatch?.Part?.Name ?? string.Empty,
                            StkCount = 1
                        })
                        .ToList();
                    return summary;
                }).ToList()
            };
            await PopulatePartAvailabilityAsync(
                result.AvailableParts, result.MissingParts,
                selectedOrders.SelectMany(order => order.OrderParts));
            return result;
        }

        private async Task PopulatePartAvailabilityAsync(
            List<OrderPartDto> availableParts,
            List<OrderPartDto> missingParts,
            IEnumerable<OrderParts> orderParts)
        {
            var parts = orderParts
                .Where(orderPart => orderPart.Deficit > 0)
                .GroupBy(orderPart => orderPart.PartId)
                .Select(group => new
                {
                    PartId = group.Key,
                    Part = group.First().Part,
                    Deficit = group.Sum(orderPart => (long)orderPart.Deficit)
                })
                .ToList();
            if (!parts.Any()) return;

            var partIds = parts.Select(op => op.PartId).Distinct().ToList();

            var availableBatches = await _partBatchRepository.GetAllAsync(
                filter: x => partIds.Contains(x.PartId) && x.Status == "AVAILABLE",
                orderBy: q => q.OrderBy(x => x.ReceivedDate),
                trackChanges: false
            );

            // Only include batches whose latest history is a StockIn in a warehouse area
            var warehouseStockInBatches = new List<PartBatch>();
            foreach (var batch in availableBatches)
            {
                if (await _partHistoryService.IsWarehouseStockInAsync(batch.StkNumber))
                    warehouseStockInBatches.Add(batch);
            }

            var availableBatchesByPart = warehouseStockInBatches
                .GroupBy(b => b.PartId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var orderPart in parts)
            {
                var partQty = orderPart.Part?.Qty ?? 0;

                var batches = availableBatchesByPart.TryGetValue(orderPart.PartId, out var list)
                    ? list
                    : new List<PartBatch>();

                if (partQty <= 0)
                {
                    // Cannot calculate required STKs — treat requirement as missing
                    missingParts.Add(new OrderPartDto
                    {
                        PartId = orderPart.PartId,
                        PartNumber = orderPart.Part!.Name,
                        StkCount = 1
                    });
                    continue;
                }

                var requiredStks = Math.Ceiling((decimal)orderPart.Deficit / partQty);
                if (requiredStks > int.MaxValue)
                    throw new InvalidOperationException($"The STK requirement for part {orderPart.PartId} exceeds the supported limit.");
                var stksNeeded = (int)requiredStks;
                var stksAvailable = batches.Count;

                // Return only the STKs required for this part.
                foreach (var batch in batches.Take(stksNeeded))
                {
                    availableParts.Add(new OrderPartDto
                    {
                        StkNumber = batch.StkNumber,
                        PartId = batch.Id,
                        PartNumber = orderPart.Part!.Name,
                        StkCount = 1
                    });
                }

                // Deficit entry when available STKs are not enough
                if (stksAvailable < stksNeeded)
                {
                    missingParts.Add(new OrderPartDto
                    {
                        PartId = orderPart.PartId,
                        PartNumber = orderPart.Part!.Name,
                        StkCount = stksNeeded - stksAvailable
                    });
                }
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _orderRepository.GetByAsync(x => x.Id == id, includeProperties: "OrderItems");
            if (existing == null) throw new KeyNotFoundException("Order not found.");

            var batchIds = existing.OrderItems.Select(x => x.PartBatchId).Distinct().ToList();
            if (batchIds.Any())
            {
                var batches = await _partBatchRepository.GetByIdsWithLockAsync(batchIds);
                foreach (var batch in batches)
                {
                    if (batch.Status == "RESERVED")
                    {
                        batch.Status = "AVAILABLE";
                        batch.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }

            await _orderRepository.DeleteAsync(existing);
            return true;
        }

        public async Task<SmtGetOrderResponseDto> GetByLotNumber(string lotNumber, int productId)
        {
            if (string.IsNullOrWhiteSpace(lotNumber))
                throw new ArgumentException("LotNumber is required.");

            if (productId <= 0)
                throw new ArgumentException("ProductId must be greater than zero.");

            var orderLot = await _orderLotService.GetByLotNumberAsync(lotNumber);
            if (orderLot == null)
                throw new KeyNotFoundException("Order lot not found.");

            var orders = await _orderRepository.GetAllAsync(
                filter: x => x.OrderPoLot.OrderLotId == orderLot.Id &&
                    x.OrderLotProduct != null && x.OrderLotProduct.ProductId == productId,
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Customer,OrderLotProduct.Product.ProductParts,OrderParts.Part,OrderParts.OrderPartStks.PartBatch.Part,OrderParts.OrderPartStks.PartBatch.PartHistories,OrderParts.Line,OrderParts.Machine,OrderPoLot.OrderLot,OrderPoLot.OrderPO"
            );

            var orderList = orders.ToList();
            if (orderList.Count == 0) throw new KeyNotFoundException("Order not found.");

            var first = orderList.First();
            // if (first.Status == OrderStatus.SmtCompleted || first.Status == OrderStatus.SmtRegister)
            //     throw new KeyNotFoundException("Order not found.");

            var acceptedStks = orderList
                .SelectMany(order => order.OrderParts.SelectMany(orderPart => orderPart.OrderPartStks
                    .Select(link => link.PartBatch)
                    .Where(batch => batch.PartHistories.Any(history =>
                        history.AreaId == 3 &&
                        history.Action == PartBatchHistoryAction.Acceptance))
                    .Select(batch => new { OrderPart = orderPart, PartBatch = batch })))
                .ToList();

            var orderParts = orderList.SelectMany(order => order.OrderParts).ToList();
            var partIds = orderParts.Select(part => part.PartId).Distinct().ToList();
            var unassignedBatches = await _dbContext.PartBatches
                .AsNoTracking()
                .Where(batch =>
                    partIds.Contains(batch.PartId) &&
                    !batch.OrderPartStks.Any() &&
                    batch.PartHistories.Any(history =>
                        history.AreaId == 3 &&
                        history.Action == PartBatchHistoryAction.Acceptance &&
                        !batch.PartHistories.Any(newer => newer.Id > history.Id)) &&
                    !_dbContext.Smts.Any(smt =>
                        smt.LotId == orderLot.Id && smt.PartBatchId == batch.Id))
                .ToListAsync();

            acceptedStks.AddRange(unassignedBatches.SelectMany(batch => orderParts
                .Where(orderPart => orderPart.PartId == batch.PartId)
                .Select(orderPart => new { OrderPart = orderPart, PartBatch = batch })));

            var activeSmts = await _dbContext.Smts
                .AsNoTracking()
                .Where(smt =>
                    smt.LotId != orderLot.Id &&
                    partIds.Contains(smt.PartBatch!.PartId) &&
                    !_dbContext.Smts.Any(newer =>
                        newer.PartBatchId == smt.PartBatchId && newer.Id > smt.Id) &&
                    smt.PartBatch.PartHistories.Any(history =>
                        history.AreaId == 3 &&
                        history.Action == PartBatchHistoryAction.Register &&
                        !smt.PartBatch.PartHistories.Any(newer => newer.Id > history.Id)))
                .Include(smt => smt.PartBatch)
                .ToListAsync();

            var sourceLotIds = activeSmts.Select(smt => smt.LotId).Distinct().ToList();
            var sourceOrders = activeSmts.Count == 0 ? [] : (await _orderRepository.GetAllAsync(
                filter: order => sourceLotIds.Contains(order.OrderPoLot.OrderLotId) &&
                    order.OrderParts.Any(part => partIds.Contains(part.PartId)),
                includeProperties: "OrderPoLot,OrderLotProduct.Product.ProductParts,OrderParts"))
                .ToList();
            var sourceOrdersByLot = sourceOrders.ToLookup(order => order.OrderPoLot.OrderLotId);
            var targetPositions = partIds.ToDictionary(
                partId => partId, partId => FindUniqueSmtPosition(orderList, partId));

            foreach (var smt in activeSmts)
            {
                var batch = smt.PartBatch!;
                var sourcePosition = FindUniqueSmtPosition(sourceOrdersByLot[smt.LotId], batch.PartId);
                if (!sourcePosition.HasValue || sourcePosition != targetPositions[batch.PartId])
                    continue;

                acceptedStks.AddRange(orderParts
                    .Where(orderPart => orderPart.PartId == batch.PartId)
                    .Select(orderPart => new { OrderPart = orderPart, PartBatch = batch }));
            }

            var firstCompleteRouteByInventoryCode = acceptedStks
                .Where(item =>
                    item.OrderPart.LineId.HasValue &&
                    item.OrderPart.MachineId.HasValue)
                .GroupBy(item => item.OrderPart.Part.Code)
                .ToDictionary(group => group.Key, group => group.First().OrderPart);

            return new SmtGetOrderResponseDto
            {
                Customer = first.Customer?.Adapt<CustomerDto>(),
                Product = first.OrderLotProduct?.Product?.Adapt<ProductDto>(),
                PCBModelFace = first.PCBModelFace,
                Details = [.. acceptedStks
                    .GroupBy(item =>
                    {
                        var routing = item.OrderPart;
                        if ((!routing.LineId.HasValue || !routing.MachineId.HasValue) &&
                            firstCompleteRouteByInventoryCode.TryGetValue(
                                routing.Part.Code,
                                out var completeRouting))
                        {
                            routing = completeRouting;
                        }

                        return new
                        {
                            InventoryCode = item.OrderPart.Part.Code,
                            routing.LineId,
                            routing.MachineId
                        };
                    })
                    .Select(group =>
                    {
                        var routedOrderPart = group
                            .Select(item => item.OrderPart)
                            .FirstOrDefault(orderPart =>
                                orderPart.LineId == group.Key.LineId &&
                                orderPart.MachineId == group.Key.MachineId);

                        return new ItemDetail
                        {
                            InventoryCode = group.Key.InventoryCode,
                            PartNumber = group.First().OrderPart.Part.Name,
                            ZNumber = first.OrderLotProduct?.Product?.ProductParts
                                .FirstOrDefault(productPart =>
                                    productPart.PartId == group.First().OrderPart.PartId)
                                ?.JetNumber ?? 0,
                            Line = routedOrderPart?.Line?.Adapt<LineDto>(),
                            Machine = routedOrderPart?.Machine?.Adapt<MachineDto>(),
                            StkList = [.. group
                                .Select(item => item.PartBatch.StkNumber)
                                .Distinct()]
                        };
                    })]
            };
        }

        private static (int ProductId, int PartId, int JetNumber, int LineId, int MachineId)?
            FindUniqueSmtPosition(IEnumerable<Order> orders, int partId)
        {
            (int ProductId, int PartId, int JetNumber, int LineId, int MachineId)? position = null;
            foreach (var order in orders.Where(order => order.OrderParts.Any(part => part.PartId == partId)))
            {
                var routes = order.OrderParts
                    .Where(part => part.PartId == partId)
                    .SelectMany(part => (order.OrderLotProduct?.Product?.ProductParts ?? [])
                        .Where(bom => bom.PartId == partId &&
                            (!part.LineId.HasValue || bom.LineId == part.LineId) &&
                            (!part.MachineId.HasValue || bom.MachineId == part.MachineId))
                        .Select(bom => new
                        {
                            ProductId = order.OrderLotProduct?.ProductId,
                            bom.JetNumber,
                            LineId = part.LineId ?? bom.LineId,
                            MachineId = part.MachineId ?? bom.MachineId
                        }))
                    .Distinct()
                    .ToList();

                if (routes.Count != 1)
                    return null;

                var route = routes[0];
                if (route.ProductId is not > 0 || route.LineId is not > 0 || route.MachineId is not > 0)
                    return null;

                var current = (route.ProductId.Value, partId, route.JetNumber,
                    route.LineId.Value, route.MachineId.Value);
                if (position.HasValue && position.Value != current)
                    return null;

                position = current;
            }
            return position;
        }

        public async Task<bool> DeleteOrderItemAsync(int orderId, int orderItemId, string reason)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var order = await _orderRepository.GetByAsync(
                    x => x.Id == orderId,
                    includeProperties: "OrderItems,MaterialFeedings"
                );

                if (order == null)
                    throw new KeyNotFoundException("Order not found.");

                if (!string.Equals(order.Status, "CREATED", StringComparison.OrdinalIgnoreCase) || order.MaterialFeedings.Any())
                    throw new InvalidOperationException("Hanya order dengan status CREATED yang dapat dihapus/disesuaikan item-nya.");

                if (order.OrderItems.Count <= 1)
                    throw new InvalidOperationException("Tidak dapat menghapus item terakhir (minimal harus ada 1 item dalam order).");

                var orderItem = order.OrderItems.FirstOrDefault(x => x.Id == orderItemId);
                if (orderItem == null)
                    throw new KeyNotFoundException("Order item not found in this order.");

                var batch = await _partBatchRepository.GetByAsync(x => x.Id == orderItem.PartBatchId);
                if (batch != null)
                {
                    // 1. Update Batch status back to AVAILABLE in Stock In
                    batch.Status = "AVAILABLE";
                    batch.UpdatedAt = DateTime.UtcNow;
                    await _partBatchRepository.UpdateAsync(batch);

                    // 2. Find target warehouse / stock-in area for PartHistory
                    var lastStockInHistory = await _dbContext.PartHistories
                        .Where(h => h.PartBatchId == batch.Id && h.Action == PartBatchHistoryAction.StockIn)
                        .OrderByDescending(h => h.Id)
                        .FirstOrDefaultAsync();

                    int targetAreaId = lastStockInHistory?.AreaId ?? 0;
                    if (targetAreaId <= 0)
                    {
                        var whArea = await _dbContext.Areas.FirstOrDefaultAsync(a => a.Name.Contains("Warehouse") || a.Name.Contains("WH"));
                        targetAreaId = whArea?.Id ?? 1;
                    }

                    // 3. Create PartHistory record with Action = StockIn
                    var newHistory = new PartHistory
                    {
                        PartBatchId = batch.Id,
                        AreaId = targetAreaId,
                        Action = PartBatchHistoryAction.StockIn,
                        Remarks = string.IsNullOrWhiteSpace(reason) 
                            ? $"Returned to Stock In from deleted item in Order #{order.OrderNumber}"
                            : $"Returned to Stock In from Order #{order.OrderNumber} (Reason: {reason})",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    await _dbContext.PartHistories.AddAsync(newHistory);
                }

                // 4. Hapus order item secara langsung dari order_items
                _dbContext.OrderItems.Remove(orderItem);

                order.UpdatedAt = DateTime.UtcNow;
                try
                {
                    if (_currentUserService != null && _currentUserService.UserId > 0)
                    {
                        order.UpdatedBy = _currentUserService.UserId;
                    }
                }
                catch { }

                await _dbContext.SaveChangesAsync();

                _logger.LogInformation("Deleted OrderItem {OrderItemId} from Order {OrderId} and returned STK to Stock In. Reason: {Reason}", orderItemId, orderId, reason);

                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to delete OrderItem {OrderItemId} from Order {OrderId}", orderItemId, orderId);
                throw;
            }
        }
    }
}
