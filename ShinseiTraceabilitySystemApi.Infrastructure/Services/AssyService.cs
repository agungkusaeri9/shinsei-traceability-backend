using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class AssyService : IAssyService
{
    private readonly IGenericRepository<Assy> _assyRepository;
    private readonly IGenericRepository<OrderLot> _orderLotRepository;
    private readonly IPartBatchRepository _partBatchRepository;
    private readonly ICurrentUserService _currentUserService;

    public AssyService(
        IGenericRepository<Assy> assyRepository,
        IGenericRepository<OrderLot> orderLotRepository,
        IPartBatchRepository partBatchRepository,
        ICurrentUserService currentUserService)
    {
        _assyRepository = assyRepository;
        _orderLotRepository = orderLotRepository;
        _partBatchRepository = partBatchRepository;
        _currentUserService = currentUserService;
    }

    public async Task<List<AssyDto>> CreateAsync(AssyCreateDto dto)
    {
        if (dto.Stks == null || !dto.Stks.Any())
            throw new InvalidOperationException("At least one STK number is required.");

        var orderLot = await _orderLotRepository.GetByAsync(x => x.Id == dto.LotId);
        if (orderLot == null)
            throw new KeyNotFoundException($"OrderLot with ID {dto.LotId} not found.");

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

        var userId = _currentUserService.UserId;
        var result = new List<AssyDto>();

        foreach (var stk in stkNumbers)
        {
            var batch = foundStkMap[stk];
            var entity = new Assy
            {
                LotId = dto.LotId,
                PartBatchId = batch.Id,
                UserId = userId
            };

            var saved = await _assyRepository.AddAsync(entity);
            result.Add(new AssyDto
            {
                Id = saved.Id,
                LotId = saved.LotId,
                LotNumber = orderLot.LotNumber,
                PartBatchId = saved.PartBatchId,
                StkNumber = batch.StkNumber,
                UserId = saved.UserId,
                CreatedAt = saved.CreatedAt,
                UpdatedAt = saved.UpdatedAt
            });
        }

        return result;
    }
}