using System.Transactions;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Extentions;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class AssyService : IAssyService
{
    private const int SmtAreaId = 3;
    private const int AssemblyAreaId = 4;
    private const int FinishGoodAreaId = 5;

    private readonly IGenericRepository<Assy> _assyRepository;
    private readonly IGenericRepository<AssyBox> _assyBoxRepository;
    private readonly IGenericRepository<OrderLot> _orderLotRepository;
    private readonly IGenericRepository<Box> _boxRepository;
    private readonly IPartBatchRepository _partBatchRepository;
    private readonly ISmtRepository _smtRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPartHistoryService _partHistoryService;

    public AssyService(
        IGenericRepository<Assy> assyRepository,
        IGenericRepository<AssyBox> assyBoxRepository,
        IGenericRepository<OrderLot> orderLotRepository,
        IGenericRepository<Box> boxRepository,
        IPartBatchRepository partBatchRepository,
        ISmtRepository smtRepository,
        ICurrentUserService currentUserService,
        IPartHistoryService partHistoryService)
    {
        _assyRepository = assyRepository;
        _assyBoxRepository = assyBoxRepository;
        _orderLotRepository = orderLotRepository;
        _boxRepository = boxRepository;
        _partBatchRepository = partBatchRepository;
        _smtRepository = smtRepository;
        _currentUserService = currentUserService;
        _partHistoryService = partHistoryService;
    }

    public async Task<PartHistoryDto> AcceptanceAsync(AssyAcceptanceDto dto)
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
            string.Equals(areaName, "WH2", StringComparison.OrdinalIgnoreCase);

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
                "STK must have its latest history in Warehouse 2 or Receiving with StockOut action.");
        }

        return await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
        {
            StkNumber = stkNumber,
            AreaId = AssemblyAreaId,
            Action = PartBatchHistoryAction.Acceptance,
            Remark = "Accepted by Assembly"
        });
    }

    public async Task<AssyDto> CreateAsync(AssyCreateDto dto)
    {
        var orderLot = await _orderLotRepository.GetByAsync(x => x.LotNumber == dto.LotNumber);
        if (orderLot == null)
            throw new KeyNotFoundException($"OrderLot with LotNumber {dto.LotNumber} not found.");

        var smtBatches = (await _smtRepository.GetAllAsync(
            filter: smt => smt.Lot!.LotNumber == dto.LotNumber,
            includeProperties: "PartBatch,PartBatch.PartHistories"))
            .Where(smt => smt.PartBatch != null)
            .Select(smt => smt.PartBatch!)
            .DistinctBy(batch => batch.Id)
            .ToList();

        var requestedStks = dto.Stks?
            .Where(stk => !string.IsNullOrWhiteSpace(stk))
            .Select(stk => stk.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];

        var assyBatches = requestedStks.Count == 0
            ? []
            : (await _partBatchRepository.GetAllAsync(
                filter: batch => requestedStks.Contains(batch.StkNumber),
                includeProperties: "PartHistories"))
                .DistinctBy(batch => batch.Id)
                .ToList();

        var foundStks = assyBatches
            .Select(batch => batch.StkNumber)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingStks = requestedStks
            .Where(stk => !foundStks.Contains(stk))
            .ToList();

        if (missingStks.Count != 0)
            throw new KeyNotFoundException($"STK numbers not found: {string.Join(", ", missingStks)}.");

        if (assyBatches.GroupBy(batch => batch.PartId).Any(group => group.Count() > 1))
            throw new InvalidOperationException("Only one DTO STK per part can be registered in a request.");

        var invalidStks = new List<string>();
        foreach (var partBatch in assyBatches)
        {
            PartHistoryDto? latestHistory = null;
            try
            {
                latestHistory = await _partHistoryService.GetLatestByStkNumberAsync(partBatch.StkNumber);
            }
            catch (KeyNotFoundException)
            {
                // No history means the STK has not passed Assembly acceptance.
            }

            var isAcceptedByAssembly =
                latestHistory?.AreaId == AssemblyAreaId &&
                string.Equals(
                    latestHistory.Action,
                    nameof(PartBatchHistoryAction.Acceptance),
                    StringComparison.OrdinalIgnoreCase);

            if (!isAcceptedByAssembly)
                invalidStks.Add(partBatch.StkNumber);
        }

        if (invalidStks.Count != 0)
        {
            throw new InvalidOperationException(
                $"STKs must be accepted in the Assembly area before registration: {string.Join(", ", invalidStks)}.");
        }

        if (smtBatches.Count == 0 && assyBatches.Count == 0)
            throw new KeyNotFoundException($"No SMT or Assy part batches found for lot {dto.LotNumber}.");

        if (assyBatches.Count != 0)
        {
            var assyBatchIds = assyBatches.Select(batch => batch.Id).ToList();
            var existingAssys = await _assyRepository.GetAllAsync(
                filter: assy => assy.LotId == orderLot.Id &&
                    assy.PartBatchId.HasValue &&
                    assyBatchIds.Contains(assy.PartBatchId.Value));

            if (existingAssys.Any())
            {
                var duplicateStkNumbers = existingAssys.Join(
                    assyBatches,
                    assy => assy.PartBatchId,
                    batch => batch.Id,
                    (_, batch) => batch.StkNumber);
                throw new ConflictException(
                    $"STK numbers already exist for this lot: {string.Join(", ", duplicateStkNumbers)}");
            }
        }

        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        var userId = _currentUserService.UserId;
        var parts = new List<PartDetail>();
        Assy? lastSaved = null;

        if (assyBatches.Count != 0)
        {
            var incomingByPartId = assyBatches.ToDictionary(batch => batch.PartId);
            var incomingPartIds = incomingByPartId.Keys.ToList();
            var incomingBatchIds = assyBatches.Select(batch => batch.Id).ToList();
            var previousBatches = (await _assyRepository.GetAllAsync(
                filter: assy => assy.PartBatchId.HasValue &&
                    !incomingBatchIds.Contains(assy.PartBatchId.Value) &&
                    incomingPartIds.Contains(assy.PartBatch!.PartId) &&
                    assy.PartBatch.PartHistories.Any(history =>
                        history.AreaId == AssemblyAreaId &&
                        history.Action == PartBatchHistoryAction.Register &&
                        !assy.PartBatch.PartHistories.Any(newer => newer.Id > history.Id)),
                includeProperties: "PartBatch"))
                .Where(assy => assy.PartBatch != null)
                .Select(assy => assy.PartBatch!)
                .DistinctBy(batch => batch.Id);

            foreach (var previousBatch in previousBatches)
            {
                var incoming = incomingByPartId[previousBatch.PartId];
                await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
                {
                    StkNumber = previousBatch.StkNumber,
                    AreaId = AssemblyAreaId,
                    Action = PartBatchHistoryAction.Finish,
                    Remark = $"Replaced by STK {incoming.StkNumber} for lot {dto.LotNumber}"
                });
            }
        }

        if (requestedStks.Count == 0)
        {
            lastSaved = await _assyRepository.GetByAsync(
                assy => assy.LotId == orderLot.Id && !assy.PartBatchId.HasValue);

            lastSaved ??= await _assyRepository.AddAsync(new Assy
            {
                LotId = orderLot.Id,
                PartBatchId = null,
                UserId = userId
            });
        }

        foreach (var batch in assyBatches)
        {
            lastSaved = await _assyRepository.AddAsync(new Assy
            {
                LotId = orderLot.Id,
                PartBatchId = batch.Id,
                UserId = userId
            });

            parts.Add(new PartDetail
            {
                PartBatchId = batch.Id,
                StkNumber = batch.StkNumber
            });
        }

        foreach (var batch in assyBatches
                     .Concat(smtBatches.Where(batch =>
                     {
                         var latestHistory = batch.PartHistories.MaxBy(history => history.Id);
                         return latestHistory?.AreaId == SmtAreaId &&
                             latestHistory.Action == PartBatchHistoryAction.Finish;
                     }))
                     .DistinctBy(batch => batch.Id))
        {
            await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
            {
                StkNumber = batch.StkNumber,
                AreaId = AssemblyAreaId,
                Action = PartBatchHistoryAction.Register,
                Remark = $"Assy registration for lot {dto.LotNumber}"
            });
        }

        transaction.Complete();

        return new AssyDto
        {
            LotId = orderLot.Id,
            LotNumber = orderLot.LotNumber,
            Parts = parts,
            UserId = userId,
            CreatedAt = lastSaved?.CreatedAt,
            UpdatedAt = lastSaved?.UpdatedAt
        };
    }

    public async Task<AssyBoxDto> FinishAsync(AssyBoxCreateDto dto)
    {
        var orderLot = await _orderLotRepository.GetByAsync(x => x.LotNumber == dto.LotNumber);
        if (orderLot == null)
            throw new KeyNotFoundException($"OrderLot with LotNumber {dto.LotNumber} not found.");

        var box = await _boxRepository.GetByAsync(x => x.Name == dto.BoxName);
        if (box == null)
            throw new KeyNotFoundException($"Box with Name {dto.BoxName} not found.");

        if (box.Used)
        {
            var existingBoxes = await _assyBoxRepository.GetAllAsync(
                filter: x => x.BoxId == box.Id && x.DeliveredAt == null,
                orderBy: q => q.OrderByDescending(x => x.Id)
            );
            var existing = existingBoxes.FirstOrDefault();
            if (existing != null && existing.LotId != orderLot.Id)
            {
                var existingLot = await _orderLotRepository.GetByAsync(x => x.Id == existing.LotId);
                throw new InvalidOperationException(
                    $"Box is already used by lot {existingLot?.LotNumber ?? existing.LotId.ToString()}.");
            }

            if (existing != null && existing.LotId == orderLot.Id)
            {
                throw new ConflictException(
                    $"Box {box.Name} is already finished for lot {orderLot.LotNumber}.");
            }
        }

        using var finishTransaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        var userId = _currentUserService.UserId;
        var entity = new AssyBox
        {
            LotId = orderLot.Id,
            BoxId = box.Id,
            UserId = userId
        };

        var saved = await _assyBoxRepository.AddAsync(entity);

        box.Used = true;
        await _boxRepository.UpdateAsync(box);
        await CreateLotPartHistoriesAsync(
            orderLot,
            AssemblyAreaId,
            PartBatchHistoryAction.Finish,
            $"Assy finish for lot {orderLot.LotNumber}, box {box.Name}");
        finishTransaction.Complete();

        return new AssyBoxDto
        {
            Id = saved.Id,
            LotId = saved.LotId,
            LotNumber = orderLot.LotNumber,
            Boxes =
            [
                new BoxDetails
                {
                    BoxId = saved.BoxId,
                    BoxName = box.Name
                }
            ],
            UserId = saved.UserId,
            CreatedAt = saved.CreatedAt,
            UpdatedAt = saved.UpdatedAt
        };
    }

    public async Task<AssyBoxDto> CreateDeliveredAsync(AssyBoxDelivered dto)
    {
        var boxNames = dto.BoxNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (boxNames.Count == 0)
            throw new ArgumentException("BoxNames cannot be empty.");

        var boxes = await _boxRepository.GetAllAsync(
            filter: box => boxNames.Contains(box.Name));
        var boxByName = boxes.ToDictionary(
            box => box.Name,
            StringComparer.OrdinalIgnoreCase);
        var missingBoxNames = boxNames
            .Where(name => !boxByName.ContainsKey(name))
            .ToList();

        if (missingBoxNames.Count != 0)
            throw new KeyNotFoundException(
                $"Boxes not found: {string.Join(", ", missingBoxNames)}.");

        var unusedBoxNames = boxes
            .Where(box => !box.Used)
            .Select(box => box.Name)
            .ToList();
        if (unusedBoxNames.Count != 0)
            throw new InvalidOperationException(
                $"Boxes are not used yet: {string.Join(", ", unusedBoxNames)}.");

        var boxIds = boxes.Select(box => box.Id).ToList();
        var activeAssyBoxes = await _assyBoxRepository.GetAllAsync(
            filter: assyBox => boxIds.Contains(assyBox.BoxId) && assyBox.DeliveredAt == null);
        var activeBoxIds = activeAssyBoxes.Select(assyBox => assyBox.BoxId).ToHashSet();
        var boxesWithoutAssignment = boxes
            .Where(box => !activeBoxIds.Contains(box.Id))
            .Select(box => box.Name)
            .ToList();

        if (boxesWithoutAssignment.Count != 0)
            throw new KeyNotFoundException(
                $"No active AssyBox records found for: {string.Join(", ", boxesWithoutAssignment)}.");

        var lotIds = activeAssyBoxes.Select(assyBox => assyBox.LotId).Distinct().ToList();
        if (lotIds.Count != 1)
            throw new InvalidOperationException("All delivered boxes must belong to the same lot.");

        var orderLot = await _orderLotRepository.GetByAsync(x => x.Id == lotIds[0]);
        if (orderLot == null)
            throw new KeyNotFoundException($"OrderLot with ID {lotIds[0]} not found.");

        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        var deliveredAt = DateTime.Now;
        var updatedAssyBoxes = new List<AssyBox>();

        foreach (var assyBox in activeAssyBoxes)
        {
            assyBox.DeliveredAt = deliveredAt;
            assyBox.UpdatedAt = deliveredAt;
            updatedAssyBoxes.Add(await _assyBoxRepository.UpdateAsync(assyBox));
        }

        foreach (var box in boxes)
        {
            box.Used = false;
            await _boxRepository.UpdateAsync(box);
        }

        await CreateLotPartHistoriesAsync(
            orderLot,
            FinishGoodAreaId,
            PartBatchHistoryAction.Delivered,
            $"Assy delivered for lot {orderLot.LotNumber}, boxes {string.Join(", ", boxNames)}");
        transaction.Complete();

        var first = updatedAssyBoxes[0];
        return new AssyBoxDto
        {
            Id = first.Id,
            LotId = first.LotId,
            LotNumber = orderLot.LotNumber,
            Boxes = boxNames.Select(name => boxByName[name]).Select(box => new BoxDetails
            {
                BoxId = box.Id,
                BoxName = box.Name
            }).ToList(),
            UserId = first.UserId,
            CreatedAt = first.CreatedAt,
            UpdatedAt = first.UpdatedAt,
            DeliveredAt = deliveredAt
        };
    }

    private async Task CreateLotPartHistoriesAsync(
        OrderLot orderLot,
        int areaId,
        PartBatchHistoryAction action,
        string remark)
    {
        var smtBatches = (await _smtRepository.GetAllAsync(
            filter: smt => smt.LotId == orderLot.Id,
            includeProperties: "PartBatch,PartBatch.PartHistories"))
            .Where(smt => smt.PartBatch != null)
            .Select(smt => smt.PartBatch!);

        var assyBatches = (await _assyRepository.GetAllAsync(
            filter: assy => assy.LotId == orderLot.Id && assy.PartBatchId.HasValue,
            includeProperties: "PartBatch,PartBatch.PartHistories"))
            .Where(assy => assy.PartBatch != null)
            .Select(assy => assy.PartBatch!)
            .ToList();

        var batches = smtBatches.Concat(assyBatches);
        if (action == PartBatchHistoryAction.Finish)
        {
            var dtoBatchIds = assyBatches.Select(batch => batch.Id).ToHashSet();
            batches = smtBatches.Where(batch =>
            {
                var latest = batch.PartHistories.MaxBy(history => history.Id);
                return !dtoBatchIds.Contains(batch.Id) &&
                    latest?.AreaId == AssemblyAreaId &&
                    latest.Action == PartBatchHistoryAction.Register;
            });
        }

        if (action == PartBatchHistoryAction.Delivered)
        {
            batches = batches.Where(batch =>
            {
                var latest = batch.PartHistories.MaxBy(history => history.Id);
                return latest?.AreaId == AssemblyAreaId &&
                    (latest.Action == PartBatchHistoryAction.Register ||
                     latest.Action == PartBatchHistoryAction.Finish);
            });
        }

        foreach (var batch in batches
                     .DistinctBy(batch => batch.Id)
                     .Where(batch => batch.PartHistories
                         .MaxBy(history => history.Id)?.Action != PartBatchHistoryAction.Delivered))
        {
            await _partHistoryService.CreatePartHistory(new PartHistoryCreateDto
            {
                StkNumber = batch.StkNumber,
                AreaId = areaId,
                Action = action,
                Remark = remark
            });
        }
    }
}