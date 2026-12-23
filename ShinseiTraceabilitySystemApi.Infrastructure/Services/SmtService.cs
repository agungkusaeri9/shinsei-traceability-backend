using System.Transactions;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class SmtService : ISmtService
    {
        private const int SmtAreaId = 3; // SMT area

        private readonly ISmtRepository _smtRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IPartBatchRepository _partBatchRepository;
        private readonly IPartHistoryService _partHistoryService;
        private readonly IPrinterService _printerService;
        private readonly IPrinterConfigRepository _printerConfigRepository;
        private readonly ICurrentUserService _currentUserService;
        private readonly ILogger<SmtService> _logger;
        private readonly IActivityLogService? _activityLogService;

        public SmtService(
            ISmtRepository smtRepository,
            IOrderRepository orderRepository,
            IPartBatchRepository partBatchRepository,
            IPartHistoryService partHistoryService,
            IPrinterService printerService,
            IPrinterConfigRepository printerConfigRepository,
            ICurrentUserService currentUserService,
            ILogger<SmtService> logger,
            IActivityLogService? activityLogService = null)
        {
            _smtRepository = smtRepository;
            _orderRepository = orderRepository;
            _partBatchRepository = partBatchRepository;
            _partHistoryService = partHistoryService;
            _printerService = printerService;
            _printerConfigRepository = printerConfigRepository;
            _currentUserService = currentUserService;
            _logger = logger;
            _activityLogService = activityLogService;
        }

        public async Task<PartHistoryDto> AcceptanceAsync(SmtAcceptanceDto dto)
        {
            var stkNumber = dto.StkNumber?.Trim();
            if (string.IsNullOrWhiteSpace(stkNumber))
                throw new ArgumentException("StkNumber is required.");

            var partBatch = await _partBatchRepository.GetByAsync(
                batch => batch.StkNumber == stkNumber);
                
            if (partBatch == null)
                throw new KeyNotFoundException($"PartBatch with STK {stkNumber} not found.");

            var latestHistory = await _partHistoryService.GetLatestByStkNumberAsync(stkNumber);
            var areaName = latestHistory.AreaName?.Trim();

            var isWarehouse2 =
                string.Equals(areaName, "Warehouse 2", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(areaName, "Warehouse2", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(areaName, "WH2", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(areaName, "Warehouse 1", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(areaName, "Warehouse1", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(areaName, "WH1", StringComparison.OrdinalIgnoreCase);

            var isReceiving =
                areaName?.Contains("Receiving", StringComparison.OrdinalIgnoreCase) == true ||
                areaName?.Contains("Penerimaan", StringComparison.OrdinalIgnoreCase) == true;

            var isStockOut = string.Equals(
                latestHistory.Action,
                nameof(PartBatchHistoryAction.StockOut),
                StringComparison.OrdinalIgnoreCase);

            if ((!isWarehouse2 && !isReceiving) || !isStockOut)
            {
                throw new InvalidOperationException(
                    "STK must have its latest history in Warehouse 1, Warehouse 2, or Receiving with StockOut action.");
            }

            var history = await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
            {
                StkNumber = stkNumber,
                AreaId = SmtAreaId,
                Action = PartBatchHistoryAction.Acceptance,
                Remark = "Accepted by SMT"
            });

            if (_activityLogService != null)
            {
                var actor = _currentUserService.Username ?? "System";
                await _activityLogService.LogAsync(
                    "ACCEPTANCE",
                    "SMT",
                    stkNumber,
                    $"{actor} melakukan ACCEPTANCE pada SMT (STK: {stkNumber})");
            }

            return history;
        }

        public async Task<List<SmtResponseDto>> CreateAsync(SmtRegisterDto dto)
        {
            using var logScope = _activityLogService?.SuppressLogs(typeof(Smt), typeof(Order));

            _logger.LogInformation(
                    "Registering SMT ProductId={ProductId}, " +
                    "LotNumber={LotNumber}",
                    dto.ProductId,
                    dto.LotNumber);

            if (dto.ProductId <= 0)
                throw new ArgumentException("ProductId must be greater than zero.");

            if (dto.Items == null || dto.Items.Count == 0)
                throw new InvalidOperationException("Items cannot be empty.");
            if (dto.Items.Any(item => item == null || item.PartBatchId <= 0 || item.ProductPartId <= 0))
                throw new ArgumentException("Each item requires a positive PartBatchId and ProductPartId.");
            if (dto.Items.Select(item => item.PartBatchId).Distinct().Count() != dto.Items.Count)
                throw new ArgumentException("An STK cannot be submitted more than once.");
            var partBatchIds = dto.Items.Select(item => item.PartBatchId).ToList();
            var productPartIdByBatchId = dto.Items.ToDictionary(item => item.PartBatchId, item => item.ProductPartId);

            using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);

            var existingPartBatchIds = (await _smtRepository.GetAllAsync(
                filter: smt =>
                    smt.Lot!.LotNumber == dto.LotNumber &&
                    partBatchIds.Contains(smt.PartBatchId)
            ))
            .Select(smt => smt.PartBatchId)
            .Distinct()
            .ToList();

            if (existingPartBatchIds.Any())
            {
                throw new InvalidOperationException(
                    $"PartBatches are already registered for lot {dto.LotNumber}: {string.Join(", ", existingPartBatchIds)}.");
            }

            var partBatches = (await _partBatchRepository.GetAllAsync(
                filter: pb => partBatchIds.Contains(pb.Id),
                includeProperties: "PartHistories"
            )).ToList();
            var partBatchById = partBatches.ToDictionary(pb => pb.Id);
            var missingPartBatchIds = partBatchIds
                .Where(id => !partBatchById.ContainsKey(id))
                .ToList();

            if (missingPartBatchIds.Any())
                throw new KeyNotFoundException($"PartBatches not found: {string.Join(", ", missingPartBatchIds)}.");

            var orders = (await _orderRepository.GetAllAsync(
                filter: o => o.OrderPoLot.OrderLot.LotNumber == dto.LotNumber &&
                    o.OrderLotProduct != null && o.OrderLotProduct.ProductId == dto.ProductId,
                orderBy: q => q.OrderBy(o => o.Id),
                includeProperties: "OrderPoLot.OrderLot,OrderParts.OrderPartStks,OrderLotProduct.Product.ProductParts",
                trackChanges: true
            )).ToList();

            if (orders.Count == 0)
                throw new KeyNotFoundException($"Orders for product {dto.ProductId} with lot number {dto.LotNumber} not found.");

            var lotId = orders.Select(order => order.OrderPoLot.OrderLotId).Distinct().Single();
            var availablePositions = orders.SelectMany(order => order.OrderLotProduct!.Product.ProductParts)
                .DistinctBy(part => part.Id).ToDictionary(part => part.Id);
            var positionByPartBatchId = partBatchIds.ToDictionary(id => id, id =>
            {
                if (!availablePositions.TryGetValue(productPartIdByBatchId[id], out var position) ||
                    position.ProductId != dto.ProductId || position.PartId != partBatchById[id].PartId ||
                    !orders.Any(order => order.OrderParts.Any(part => part.PartId == position.PartId)))
                    throw new ArgumentException($"ProductPart {productPartIdByBatchId[id]} does not match the product and required part for PartBatch {id}.");
                if (position.LineId is not > 0 || position.MachineId is not > 0 || position.JetNumber < 0)
                    throw new InvalidOperationException($"ProductPart {position.Id} has incomplete or invalid SMT routing.");
                return (ProductId: dto.ProductId, position.PartId, position.JetNumber,
                    LineId: position.LineId.Value, MachineId: position.MachineId.Value);
            });

            if (positionByPartBatchId.Values.Distinct().Count() != partBatchIds.Count)
                throw new InvalidOperationException("Only one STK per SMT position can be registered in a request.");

            var partIds = partBatches.Select(batch => batch.PartId).Distinct().ToList();
            var previousSmts = (await _smtRepository.GetAllAsync(
                filter: smt => !partBatchIds.Contains(smt.PartBatchId) &&
                    partIds.Contains(smt.PartBatch!.PartId) &&
                    smt.PartBatch.PartHistories.Any(history =>
                        history.AreaId == SmtAreaId && history.Action == PartBatchHistoryAction.Register &&
                        !smt.PartBatch.PartHistories.Any(newer => newer.Id > history.Id)),
                orderBy: query => query.OrderByDescending(smt => smt.Id),
                includeProperties: "PartBatch,ProductPart"))
                .OrderByDescending(smt => smt.Id)
                .DistinctBy(smt => smt.PartBatchId)
                .ToList();

            var previousLotIds = previousSmts.Select(smt => smt.LotId).Distinct().ToList();
            var previousOrders = previousSmts.Count == 0 ? [] : (await _orderRepository.GetAllAsync(
                filter: order => previousLotIds.Contains(order.OrderPoLot.OrderLotId) &&
                    order.OrderParts.Any(part => partIds.Contains(part.PartId)),
                includeProperties: "OrderPoLot,OrderLotProduct.Product.ProductParts,OrderParts.OrderPartStks"))
                .ToList();
            var previousOrdersByLot = previousOrders.ToLookup(order => order.OrderPoLot.OrderLotId);

            var previousBatchByPosition = new Dictionary<
                (int ProductId, int PartId, int JetNumber, int LineId, int MachineId), PartBatch>();
            foreach (var previousSmt in previousSmts)
            {
                var batch = previousSmt.PartBatch!;
                var batchOrders = previousOrdersByLot[previousSmt.LotId]
                    .Where(order => order.OrderParts.Any(part => part.PartId == batch.PartId))
                    .ToList();
                var assignedOrders = batchOrders
                    .Where(order => order.OrderParts.Any(part => part.PartId == batch.PartId &&
                        part.OrderPartStks.Any(link => link.PartBatchId == batch.Id)))
                    .ToList();

                // Keep routing-based resolution for legacy SMT records without assignments.
                if (assignedOrders.Count > 0)
                    batchOrders = assignedOrders;

                if (previousSmt.ProductPart is { } recordedPosition)
                {
                    if (recordedPosition.PartId != batch.PartId || recordedPosition.LineId is not > 0 ||
                        recordedPosition.MachineId is not > 0 || recordedPosition.JetNumber < 0)
                        throw new InvalidOperationException($"SMT {previousSmt.Id} has invalid recorded routing.");
                    var sourcePosition = (recordedPosition.ProductId, recordedPosition.PartId, recordedPosition.JetNumber,
                        recordedPosition.LineId.Value, recordedPosition.MachineId.Value);
                    if (!positionByPartBatchId.ContainsValue(sourcePosition))
                        continue;
                    if (!previousBatchByPosition.TryAdd(sourcePosition, batch))
                        throw new InvalidOperationException($"Multiple active STKs were found at SMT position {sourcePosition}; resolve them before registering a replacement.");
                    continue;
                }

                if (!batchOrders.Any(order => positionByPartBatchId.Values.Any(position =>
                    position.ProductId == order.OrderLotProduct?.ProductId)))
                {
                    continue;
                }

                var position = ResolvePosition(batchOrders, batch.Id, batch.PartId);
                if (!positionByPartBatchId.ContainsValue(position))
                    continue;

                if (!previousBatchByPosition.TryAdd(position, batch))
                    throw new InvalidOperationException(
                        $"Multiple active STKs were found at SMT position {position}; resolve them before registering a replacement.");
            }

            var responses = new List<SmtResponseDto>();
            foreach (var partBatchId in partBatchIds)
            {
                var partBatch = partBatchById[partBatchId];
                var position = positionByPartBatchId[partBatchId];

                if (previousBatchByPosition.TryGetValue(positionByPartBatchId[partBatchId], out var previousBatch))
                {
                    await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
                    {
                        StkNumber = previousBatch.StkNumber,
                        AreaId = SmtAreaId,
                        Action = PartBatchHistoryAction.Finish,
                        Remark = $"Replaced by STK {partBatch.StkNumber} for lot {dto.LotNumber}"
                    });
                }

                var result = await _smtRepository.AddAsync(new Smt
                {
                    LotId = lotId,
                    PartBatchId = partBatchId,
                    ProductPartId = productPartIdByBatchId[partBatchId],
                    ProductSelect = dto.ProductSelect ?? string.Empty,
                    UserId = _currentUserService.UserId
                });

                if (!partBatch.PartHistories.Any(history =>
                    history.AreaId == SmtAreaId && history.Action == PartBatchHistoryAction.Register))
                {
                    await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
                    {
                        StkNumber = partBatch.StkNumber,
                        AreaId = SmtAreaId,
                        Action = PartBatchHistoryAction.Register
                    });
                }

                if (_activityLogService != null)
                {
                    var actor = _currentUserService.Username ?? "System";
                    await _activityLogService.LogAsync(
                        "REGISTER",
                        "SMT",
                        partBatch.StkNumber,
                        $"{actor} melakukan REGISTER pada SMT (STK: {partBatch.StkNumber})");
                }

                responses.Add(new SmtResponseDto
                {
                    LotId = result.LotId,
                    ProductPartId = result.ProductPartId,
                    UserId = result.UserId,
                    LotNumber = dto.LotNumber,
                    ProductSelect = result.ProductSelect,
                    CreatedAt = result.CreatedAt,
                    UpdatedAt = result.UpdatedAt,
                    PrintStart = result.PrintStart,
                    PrintEnd = result.PrintEnd
                });
            }

            foreach (var order in orders.Where(order => order.OrderParts.Any(part =>
                partIds.Contains(part.PartId))))
            {
                foreach (var orderPart in order.OrderParts)
                {
                    foreach (var batch in partBatches.Where(batch => batch.PartId == orderPart.PartId))
                    {
                        if (!orderPart.OrderPartStks.Any(link => link.PartBatchId == batch.Id))
                        {
                            orderPart.OrderPartStks.Add(new OrderPartStk
                            {
                                OrderPartId = orderPart.Id,
                                PartBatchId = batch.Id
                            });
                        }
                    }
                }

                if (order.Status != OrderStatus.Partial)
                {
                    order.Status = OrderStatus.SmtRegister;
                    order.UpdatedAt = DateTime.UtcNow;
                }

                await _orderRepository.UpdateAsync(order);
            }

            transaction.Complete();
            return responses;
        }

        private (int ProductId, int PartId, int JetNumber, int LineId, int MachineId)
            ResolvePosition(IEnumerable<Order> orders, int partBatchId, int partId)
        {
            var positions = orders
                .Where(order => order.OrderParts.Any(part => part.PartId == partId))
                .Select(order => ResolvePosition(order, partBatchId, partId))
                .Distinct()
                .ToList();

            if (positions.Count != 1)
                throw new InvalidOperationException($"PartBatch {partBatchId} has missing or ambiguous SMT routing.");

            return positions[0];
        }

        private (int ProductId, int PartId, int JetNumber, int LineId, int MachineId)
            ResolvePosition(Order order, int partBatchId, int partId)
        {
            var positions = order.OrderParts
                .Where(part => part.PartId == partId)
                .SelectMany(part => (order.OrderLotProduct?.Product?.ProductParts ?? [])
                    .Where(productPart => productPart.PartId == partId &&
                        (!part.LineId.HasValue || productPart.LineId == part.LineId) &&
                        (!part.MachineId.HasValue || productPart.MachineId == part.MachineId))
                    .Select(productPart => new
                    {
                        ProductId = order.OrderLotProduct?.ProductId,
                        productPart.JetNumber,
                        LineId = part.LineId ?? productPart.LineId,
                        MachineId = part.MachineId ?? productPart.MachineId
                    }))
                .Distinct()
                .ToList();

            _logger.LogInformation(
                "SMT routing candidates: OrderId={OrderId}, " +
                "PartBatchId={PartBatchId}, PartId={PartId}, Positions={@Positions}",
                order.Id,
                partBatchId,
                partId,
                positions);

            if (positions.Count != 1)
                throw new InvalidOperationException($"PartBatch {partBatchId} with has missing or ambiguous SMT routing.");

            var position = positions[0];
            if (position.ProductId is not > 0 || position.LineId is not > 0 || position.MachineId is not > 0)
                throw new InvalidOperationException($"PartBatch {partBatchId} requires a product, line, and machine for SMT registration.");

            return (position.ProductId.Value, partId, position.JetNumber,
                position.LineId.Value, position.MachineId.Value);
        }

        public async Task<List<SmtResponseDto>> FinishAsync(SmtFinishDto dto)
        {
            if (dto.PrintCount <= 0)
                throw new ArgumentException("PrintCount must be greater than zero.");

            var smts = (await _smtRepository.GetAllAsync(
                filter: s => s.Lot!.LotNumber == dto.LotNumber,
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Lot,PartBatch",
                trackChanges: true
            )).ToList();

            if (smts.Count == 0)
                throw new KeyNotFoundException($"SMT with lot number {dto.LotNumber} not found.");

            using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
            var lotId = smts.Select(smt => smt.LotId).Distinct().Single();
            var registeredPartIds = smts.Select(smt => smt.PartBatch!.PartId).Distinct().ToList();
            var orders = await _orderRepository.GetAllAsync(
                filter: order => order.OrderPoLot.OrderLotId == lotId &&
                    order.OrderParts.Any(part => registeredPartIds.Contains(part.PartId)),
                trackChanges: true);
            var now = DateTime.Now;
            foreach (var smt in smts)
            {
                if (smt.PrintStart == null)
                    smt.PrintStart = now;
                else
                    smt.PrintEnd = now;

                await _smtRepository.UpdateAsync(smt);
            }

            // Print the requested copies for the lot, regardless of the number of orders.
            var printerConfig = await _printerConfigRepository.GetByAsync(pc => pc.AreaId == SmtAreaId);
            if (printerConfig == null)
                throw new KeyNotFoundException($"No printer configured for area {SmtAreaId}.");

            try
            {
                var label = new PrintSmtFinish
                {
                    IP = printerConfig.IP,
                    LotNumber = dto.LotNumber,
                    Model = dto.Model ?? "-",
                    Customer = dto.Customer ?? "-"
                };
                for (var copy = 0; copy < dto.PrintCount; copy++)
                    await _printerService.PrintSmtFinishAsync(label);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMT finish label print failed for lot {Lot}", dto.LotNumber);
                throw;
            }

            foreach (var order in orders)
            {
                if (order.Status != OrderStatus.Partial)
                {
                    order.Status = OrderStatus.SmtCompleted;
                    order.UpdatedAt = DateTime.UtcNow;
                    await _orderRepository.UpdateAsync(order);
                }
            }

            transaction.Complete();

            return smts
                .DistinctBy(smt => smt.LotId)
                .Select(smt => new SmtResponseDto
                {
                    LotId = smt.LotId,
                    UserId = smt.UserId,
                    LotNumber = smt.Lot!.LotNumber,
                    ProductSelect = smt.ProductSelect,
                    CreatedAt = smt.CreatedAt,
                    UpdatedAt = smt.UpdatedAt,
                    PrintStart = smt.PrintStart,
                    PrintEnd = smt.PrintEnd
                }).ToList();
        }

        public async Task<PaginatedList<SmtResponseDto>> GetByAsync(SmtFilter filter)
        {
            var data = await _smtRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: s => string.IsNullOrEmpty(filter.Search) || s.Lot!.LotNumber.Contains(filter.Search),
                orderBy: q => q.OrderByDescending(s => s.Id),
                includeProperties: "Lot"
            );

            var dtoList = data.Items.Select(s => new SmtResponseDto
            {
                LotId = s.LotId,
                UserId = s.UserId,
                LotNumber = s.Lot!.LotNumber,
                ProductSelect = s.ProductSelect,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                PrintStart = s.PrintStart,
                PrintEnd = s.PrintEnd
            }).ToList();

            return new PaginatedList<SmtResponseDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }
    }
}
