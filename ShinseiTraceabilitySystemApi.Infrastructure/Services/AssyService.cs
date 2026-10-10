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

    public async Task<AssyDto> CreateAsync(AssyCreateDto dto)
    {
        var orderLot = await _orderLotRepository.GetByAsync(x => x.LotNumber == dto.LotNumber);
        if (orderLot == null)
            throw new KeyNotFoundException($"OrderLot with LotNumber {dto.LotNumber} not found.");

        var smtBatches = (await _smtRepository.GetAllAsync(
            filter: smt => smt.Order!.OrderLot!.LotNumber == dto.LotNumber,
            includeProperties: "PartBatch"))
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
                filter: batch => requestedStks.Contains(batch.StkNumber)))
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

        foreach (var batch in smtBatches.Concat(assyBatches).DistinctBy(batch => batch.Id))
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
                using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
                existing.UpdatedAt = DateTime.UtcNow;
                var updated = await _assyBoxRepository.UpdateAsync(existing);
                await CreateLotPartHistoriesAsync(
                    orderLot,
                    AssemblyAreaId,
                    PartBatchHistoryAction.Finish,
                    $"Assy finish for lot {orderLot.LotNumber}, box {box.Name}");
                transaction.Complete();

                return new AssyBoxDto
                {
                    Id = updated.Id,
                    LotId = updated.LotId,
                    LotNumber = orderLot.LotNumber,
                    Boxes =
                    [
                        new BoxDetails
                        {
                            BoxId = updated.BoxId,
                            BoxName = box.Name
                        }
                    ],
                    UserId = updated.UserId,
                    CreatedAt = updated.CreatedAt,
                    UpdatedAt = updated.UpdatedAt
                };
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
        var deliveredAt = DateTime.UtcNow;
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
            filter: smt => smt.Order!.OrderLotId == orderLot.Id,
            includeProperties: "PartBatch"))
            .Where(smt => smt.PartBatch != null)
            .Select(smt => smt.PartBatch!);

        var assyBatches = (await _assyRepository.GetAllAsync(
            filter: assy => assy.LotId == orderLot.Id && assy.PartBatchId.HasValue,
            includeProperties: "PartBatch"))
            .Where(assy => assy.PartBatch != null)
            .Select(assy => assy.PartBatch!);

        foreach (var batch in smtBatches.Concat(assyBatches).DistinctBy(batch => batch.Id))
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