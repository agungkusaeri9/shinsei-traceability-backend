using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Extentions;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class AssyService : IAssyService
{
    private readonly IGenericRepository<Assy> _assyRepository;
    private readonly IGenericRepository<AssyBox> _assyBoxRepository;
    private readonly IGenericRepository<OrderLot> _orderLotRepository;
    private readonly IGenericRepository<Box> _boxRepository;
    private readonly IPartBatchRepository _partBatchRepository;
    private readonly ICurrentUserService _currentUserService;

    public AssyService(
        IGenericRepository<Assy> assyRepository,
        IGenericRepository<AssyBox> assyBoxRepository,
        IGenericRepository<OrderLot> orderLotRepository,
        IGenericRepository<Box> boxRepository,
        IPartBatchRepository partBatchRepository,
        ICurrentUserService currentUserService)
    {
        _assyRepository = assyRepository;
        _assyBoxRepository = assyBoxRepository;
        _orderLotRepository = orderLotRepository;
        _boxRepository = boxRepository;
        _partBatchRepository = partBatchRepository;
        _currentUserService = currentUserService;
    }

    public async Task<AssyDto> CreateAsync(AssyCreateDto dto)
    {

        var orderLot = await _orderLotRepository.GetByAsync(x => x.LotNumber == dto.LotNumber);
        if (orderLot == null)
            throw new KeyNotFoundException($"OrderLot with LotNumber {dto.LotNumber} not found.");

        var userId = _currentUserService.UserId;

        if (dto.Stks == null || !dto.Stks.Any())
        {
            var entity = new Assy
            {
                LotId = orderLot.Id,
                PartBatchId = null,
                UserId = userId
            };

            var saved = await _assyRepository.AddAsync(entity);
            
            return new AssyDto
            {
                LotId = saved.LotId,
                LotNumber = orderLot.LotNumber,
                Parts = [],
                UserId = saved.UserId,
                CreatedAt = saved.CreatedAt,
                UpdatedAt = saved.UpdatedAt
            };
        }

        var stkNumbers = dto.Stks
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .ToList();

        var partBatches = await _partBatchRepository.GetAllAsync(
            filter: x => stkNumbers.Contains(x.StkNumber)
        );

        var foundStkMap = partBatches.ToDictionary(x => x.StkNumber);
        var missingStks = stkNumbers.Where(stk => !foundStkMap.ContainsKey(stk)).ToList();
        if (missingStks.Any())
            throw new KeyNotFoundException($"STK numbers not found: {string.Join(", ", missingStks)}.");

        // Check if any StkNumber already exists for this LotNumber
        var partBatchIds = partBatches.Select(x => x.Id).ToList();
        var existingAssys = await _assyRepository.GetAllAsync(
            filter: x => x.LotId == orderLot.Id && partBatchIds.Contains(x.PartBatchId!.Value));
        if (existingAssys.Any())
        {
            var duplicateStkNumbers = existingAssys
                .SelectMany(a => partBatches.Where(pb => pb.Id == a.PartBatchId).Select(pb => pb.StkNumber));
            throw new ConflictException($"STK numbers already exist for this lot: {string.Join(", ", duplicateStkNumbers)}");
        }

        var parts = new List<PartDetail>();
        Assy? lastSaved = null;

        foreach (var stk in stkNumbers)
        {
            var batch = foundStkMap[stk];
            var entity = new Assy
            {
                LotId = orderLot.Id,
                PartBatchId = batch.Id,
                UserId = userId
            };

            lastSaved = await _assyRepository.AddAsync(entity);
            parts.Add(new PartDetail
            {
                PartBatchId = batch.Id,
                StkNumber = batch.StkNumber,
            });
        }

        return new AssyDto
        {
            LotId = lastSaved!.LotId,
            LotNumber = orderLot.LotNumber,
            Parts = parts,
            UserId = lastSaved.UserId,
            CreatedAt = lastSaved.CreatedAt,
            UpdatedAt = lastSaved.UpdatedAt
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
                filter: x => x.BoxId == box.Id,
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
                existing.UpdatedAt = DateTime.UtcNow;
                var updated = await _assyBoxRepository.UpdateAsync(existing);
                return new AssyBoxDto
                {
                    Id = updated.Id,
                    LotId = updated.LotId,
                    LotNumber = orderLot.LotNumber,
                    BoxId = updated.BoxId,
                    BoxName = box.Name,
                    UserId = updated.UserId,
                    CreatedAt = updated.CreatedAt,
                    UpdatedAt = updated.UpdatedAt
                };
            }
        }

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

        return new AssyBoxDto
        {
            Id = saved.Id,
            LotId = saved.LotId,
            LotNumber = orderLot.LotNumber,
            BoxId = saved.BoxId,
            BoxName = box.Name,
            UserId = saved.UserId,
            CreatedAt = saved.CreatedAt,
            UpdatedAt = saved.UpdatedAt
        };
    }

    public async Task<AssyBoxDto> CreateDeliveredAsync(AssyBoxDelivered dto)
    {
        var box = await _boxRepository.GetByAsync(x => x.Name == dto.BoxName);
        if (box == null)
            throw new KeyNotFoundException($"Box with Name {dto.BoxName} not found.");

        if (!box.Used)
            throw new InvalidOperationException("Box is not used yet.");

        var existing = await _assyBoxRepository.GetByAsync(x => x.BoxId == box.Id);
        if (existing == null)
            throw new KeyNotFoundException($"No AssyBox record found for box {dto.BoxName}.");

        existing.DeliveredAt = DateTime.UtcNow;
        var updated = await _assyBoxRepository.UpdateAsync(existing);

        box.Used = false;
        await _boxRepository.UpdateAsync(box);

        var orderLot = await _orderLotRepository.GetByAsync(x => x.Id == updated.LotId);

        return new AssyBoxDto
        {
            Id = updated.Id,
            LotId = updated.LotId,
            LotNumber = orderLot?.LotNumber,
            BoxId = updated.BoxId,
            BoxName = box.Name,
            UserId = updated.UserId,
            CreatedAt = updated.CreatedAt,
            UpdatedAt = updated.UpdatedAt,
            DeliveredAt = updated.DeliveredAt
        };
    }
}