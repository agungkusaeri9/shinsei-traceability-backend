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
        private const int AssemblyAreaId = 4;
        private const int FinishGoodAreaId = 5;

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

            var partBatchIds = dto.PartBatchIds?.Distinct().ToList() ?? [];
            if (partBatchIds.Count == 0)
                throw new InvalidOperationException("PartBatchIds cannot be empty.");

            var existingPartBatchIds = (await _smtRepository.GetAllAsync(
                filter: smt =>
                    smt.Order!.OrderLot!.LotNumber == dto.LotNumber &&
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
                filter: pb => partBatchIds.Contains(pb.Id)
            )).ToList();
            var partBatchById = partBatches.ToDictionary(pb => pb.Id);
            var missingPartBatchIds = partBatchIds
                .Where(id => !partBatchById.ContainsKey(id))
                .ToList();

            if (missingPartBatchIds.Any())
                throw new KeyNotFoundException($"PartBatches not found: {string.Join(", ", missingPartBatchIds)}.");

            var invalidStks = new List<string>();
            foreach (var partBatch in partBatches)
            {
                PartHistoryDto? latestHistory = null;
                try
                {
                    latestHistory = await _partHistoryService.GetLatestByStkNumberAsync(partBatch.StkNumber);
                }
                catch (KeyNotFoundException)
                {
                    // No history means the STK has not passed SMT acceptance.
                }

                var isAvailableInSmt =
                    latestHistory?.AreaId == SmtAreaId &&
                    (string.Equals(
                         latestHistory.Action,
                         nameof(PartBatchHistoryAction.Acceptance),
                         StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(
                         latestHistory.Action,
                         nameof(PartBatchHistoryAction.Register),
                         StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(
                         latestHistory.Action,
                         nameof(PartBatchHistoryAction.Finish),
                         StringComparison.OrdinalIgnoreCase));

                if (!isAvailableInSmt)
                    invalidStks.Add(partBatch.StkNumber);
            }

            if (invalidStks.Count != 0)
            {
                throw new InvalidOperationException(
                    $"STKs must be available in the SMT area before registration: {string.Join(", ", invalidStks)}.");
            }

            var orders = (await _orderRepository.GetAllAsync(
                filter: o => o.OrderLot!.LotNumber == dto.LotNumber,
                orderBy: q => q.OrderBy(o => o.Id),
                includeProperties: "OrderLot,OrderParts.OrderPartStks",
                trackChanges: true
            )).ToList();

            if (orders.Count == 0)
                throw new KeyNotFoundException($"Orders with lot number {dto.LotNumber} not found.");

            var orderByPartBatchId = orders
                .SelectMany(order => order.OrderParts
                    .SelectMany(orderPart => orderPart.OrderPartStks
                        .Select(stk => new { stk.PartBatchId, Order = order })))
                .GroupBy(x => x.PartBatchId)
                .ToDictionary(group => group.Key, group => group.First().Order);

            var unassignedPartBatchIds = partBatchIds
                .Where(id => !orderByPartBatchId.ContainsKey(id))
                .ToList();

            if (unassignedPartBatchIds.Any())
            {
                throw new KeyNotFoundException(
                    $"PartBatches are not assigned to lot {dto.LotNumber}: {string.Join(", ", unassignedPartBatchIds)}.");
            }

            var responses = new List<SmtResponseDto>();
            foreach (var partBatchId in partBatchIds)
            {
                var order = orderByPartBatchId[partBatchId];
                var partBatch = partBatchById[partBatchId];
                var result = await _smtRepository.AddAsync(new Smt
                {
                    OrderId = order.Id,
                    PartBatchId = partBatchId,
                    ProductSelect = dto.ProductSelect ?? string.Empty,
                    UserId = _currentUserService.UserId
                });

                await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
                {
                    StkNumber = partBatch.StkNumber,
                    AreaId = SmtAreaId,
                    Action = PartBatchHistoryAction.Register
                });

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
                    OrderId = result.OrderId,
                    UserId = result.UserId,
                    LotNumber = dto.LotNumber,
                    ProductSelect = result.ProductSelect,
                    CreatedAt = result.CreatedAt,
                    UpdatedAt = result.UpdatedAt,
                    PrintStart = result.PrintStart,
                    PrintEnd = result.PrintEnd
                });
            }

            foreach (var order in orderByPartBatchId.Values.DistinctBy(order => order.Id))
            {
                if (order.Status != OrderStatus.Partial)
                {
                    order.Status = OrderStatus.SmtRegister;
                    order.UpdatedAt = DateTime.UtcNow;
                    await _orderRepository.UpdateAsync(order);
                }
            }

            return responses;
        }

        public async Task<List<SmtResponseDto>> FinishAsync(SmtFinishDto dto)
        {
            var smts = (await _smtRepository.GetAllAsync(
                filter: s => s.Order!.OrderLot!.LotNumber == dto.LotNumber,
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Order.OrderLot,PartBatch,PartBatch.PartHistories",
                trackChanges: true
            )).ToList();

            if (smts.Count == 0)
                throw new KeyNotFoundException($"SMT with lot number {dto.LotNumber} not found.");

            using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
            var now = DateTime.Now;
            foreach (var smt in smts)
            {
                if (smt.PrintStart == null)
                    smt.PrintStart = now;
                else
                    smt.PrintEnd = now;

                await _smtRepository.UpdateAsync(smt);

                var latestHistory = smt.PartBatch!.PartHistories.MaxBy(history => history.Id);
                var isAlreadyDownstream = latestHistory?.AreaId == AssemblyAreaId ||
                    latestHistory?.AreaId == FinishGoodAreaId;

                if (!isAlreadyDownstream)
                {
                    await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
                    {
                        StkNumber = smt.PartBatch.StkNumber,
                        AreaId = SmtAreaId,
                        Action = PartBatchHistoryAction.Finish
                    });
                }
            }

            // Print one finish label for the lot, regardless of the number of orders.
            var printerConfig = await _printerConfigRepository.GetByAsync(pc => pc.AreaId == SmtAreaId);
            if (printerConfig == null)
                throw new KeyNotFoundException($"No printer configured for area {SmtAreaId}.");

            try
            {
                await _printerService.PrintSmtFinishAsync(new PrintSmtFinish
                {
                    IP = printerConfig.IP,
                    LotNumber = dto.LotNumber,
                    Model = dto.Model ?? "-",
                    Customer = dto.Customer ?? "-"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMT finish label print failed for lot {Lot}", dto.LotNumber);
                throw;
            }

            foreach (var order in smts.Select(x => x.Order!).DistinctBy(x => x.Id))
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
                .DistinctBy(smt => smt.OrderId)
                .Select(smt => new SmtResponseDto
                {
                    OrderId = smt.OrderId,
                    UserId = smt.UserId,
                    LotNumber = smt.Order!.OrderLot?.LotNumber,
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
                filter: s => string.IsNullOrEmpty(filter.Search) || s.Order!.OrderLot!.LotNumber.Contains(filter.Search),
                orderBy: q => q.OrderByDescending(s => s.Id),
                includeProperties: "Order.OrderLot"
            );

            var dtoList = data.Items.Select(s => new SmtResponseDto
            {
                OrderId = s.OrderId,
                UserId = s.UserId,
                LotNumber = s.Order!.OrderLot!.LotNumber,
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
