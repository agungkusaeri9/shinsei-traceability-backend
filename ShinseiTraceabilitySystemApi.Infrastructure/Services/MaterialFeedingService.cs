using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class MaterialFeedingService : IMaterialFeedingService
{
    private readonly IMaterialFeedingRepository _repository;
    private readonly IPartBatchRepository _partBatchRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderItemRepository _orderItemRepository;
    private readonly IUserRepository _userRepository;
    private readonly AppDbContext _dbContext;

    public MaterialFeedingService(
        IMaterialFeedingRepository repository,
        IPartBatchRepository partBatchRepository,
        IOrderRepository orderRepository,
        IOrderItemRepository orderItemRepository,   
        IUserRepository userRepository,
        AppDbContext dbContext)
    {
        _repository = repository;
        _partBatchRepository = partBatchRepository;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _userRepository = userRepository;
        _dbContext = dbContext;
    }

    public async Task<PaginatedList<MaterialFeedingDto>> GetAllAsync(MaterialFeedingFilter filter)
    {
        var data = await _repository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => (!filter.PartBatchId.HasValue || x.PartBatchId == filter.PartBatchId) &&
                         (!filter.OrderId.HasValue || x.OrderId == filter.OrderId) &&
                         (!filter.WorkerId.HasValue || x.WorkerId == filter.WorkerId),
            orderBy: q => q.OrderByDescending(x => x.Id),
            includeProperties: "Worker,PartBatch,PartBatch.Part,Order"
        );
        var dtoList = data.Items.Adapt<List<MaterialFeedingDto>>();
        return new PaginatedList<MaterialFeedingDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<MaterialFeedingDto>> GetAllWithoutPagination(MaterialFeedingFilter filter)
    {
        var data = await _repository.GetAllAsync(
            filter: x => (!filter.PartBatchId.HasValue || x.PartBatchId == filter.PartBatchId) &&
                         (!filter.OrderId.HasValue || x.OrderId == filter.OrderId) &&
                         (!filter.WorkerId.HasValue || x.WorkerId == filter.WorkerId),
            orderBy: q => q.OrderByDescending(x => x.Id)
        );
        return data.Adapt<List<MaterialFeedingDto>>();
    }

    public async Task<MaterialFeedingDto> GetByIdAsync(int id)
    {
        var entity = await _repository.GetByAsync(x => x.Id == id, includeProperties: "Worker,PartBatch,PartBatch.Part,Order");
        if (entity == null) throw new KeyNotFoundException("MaterialFeeding not found.");
        return entity.Adapt<MaterialFeedingDto>();
    }

    public async Task<MaterialFeedingDto> CreateAsync(MaterialFeedingCreateDto dto)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            // Lock PartBatch to prevent race conditions
            var lockedBatches = await _partBatchRepository.GetByIdsWithLockAsync(new List<int> { dto.PartBatchId });
            var partBatch = lockedBatches.FirstOrDefault();

            if (partBatch == null)
                throw new KeyNotFoundException($"PartBatch with ID {dto.PartBatchId} not found.");

            // Check if PartBatch is already used
            if (partBatch.Status == "Used")
                throw new InvalidOperationException($"PartBatch with ID {dto.PartBatchId} is already Used.");

            if (partBatch.ExpiredDate < dto.ProcessedDate)
                throw new InvalidOperationException($"PartBatch with ID {dto.PartBatchId} is expired.");

            // Check other foreign keys
            if (!await _orderRepository.ExistsAsync(x => x.Id == dto.OrderId))
                throw new KeyNotFoundException($"Order with ID {dto.OrderId} not found.");
            
            if (!await _userRepository.ExistsAsync(x => x.Id == dto.WorkerId))
                throw new KeyNotFoundException($"Worker (User) with ID {dto.WorkerId} not found.");

            // Check unique constraints (One-to-One with PartBatch)
            if (await _repository.ExistsAsync(x => x.PartBatchId == dto.PartBatchId))
                throw new InvalidCastException($"MaterialFeeding for PartBatch ID {dto.PartBatchId} already exists.");

            var orderItem = await _orderItemRepository.GetByAsync(x => x.OrderId == dto.OrderId && x.PartBatchId == dto.PartBatchId);
            if (orderItem == null)
                throw new InvalidOperationException($"PartBatch with ID {dto.PartBatchId} not found in Order with ID {dto.OrderId}.");
            
            

            var entity = dto.Adapt<MaterialFeeding>();
            var saved = await _repository.AddAsync(entity);

            // Update PartBatch status to "Used"
            partBatch.Status = "Used";
            await _partBatchRepository.UpdateAsync(partBatch);

            await transaction.CommitAsync();
            return saved.Adapt<MaterialFeedingDto>();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<MaterialFeedingDto?> UpdateAsync(int id, MaterialFeedingUpdateDto dto)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("MaterialFeeding not found.");

            // Lock PartBatch
            var lockedBatches = await _partBatchRepository.GetByIdsWithLockAsync(new List<int> { dto.PartBatchId });
            var partBatch = lockedBatches.FirstOrDefault();

            if (partBatch == null)
                throw new KeyNotFoundException($"PartBatch with ID {dto.PartBatchId} not found.");
            
            // Check if PartBatch is expired
            if (partBatch.ExpiredDate < dto.ProcessedDate)
                throw new InvalidOperationException($"PartBatch with ID {dto.PartBatchId} is expired.");

            // If changing PartBatch, check if new one is available
            if (existing.PartBatchId != dto.PartBatchId && partBatch.Status == "Used")
                 throw new InvalidOperationException($"PartBatch with ID {dto.PartBatchId} is already Used.");

            // Check other foreign keys
            if (!await _orderRepository.ExistsAsync(x => x.Id == dto.OrderId))
                throw new KeyNotFoundException($"Order with ID {dto.OrderId} not found.");
            
            if (!await _userRepository.ExistsAsync(x => x.Id == dto.WorkerId))
                throw new KeyNotFoundException($"Worker (User) with ID {dto.WorkerId} not found.");

            // Check unique constraints (One-to-One) excluding self
            if (await _repository.ExistsAsync(x => x.PartBatchId == dto.PartBatchId && x.Id != id))
                throw new InvalidOperationException($"MaterialFeeding for PartBatch ID {dto.PartBatchId} already exists.");

            // Check if PartBatch is in the same Order
            var orderItem = await _orderItemRepository.GetByAsync(x => x.OrderId == dto.OrderId && x.PartBatchId == dto.PartBatchId);
            if (orderItem == null)
                throw new InvalidOperationException($"PartBatch with ID {dto.PartBatchId} not found in Order with ID {dto.OrderId}.");
            

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            var updated = await _repository.UpdateAsync(existing);

            // Update Status to "Used" if not already (redundant if checking Status above, but safe)
            if (partBatch.Status != "USED")
            {
                partBatch.Status = "USED";
                await _partBatchRepository.UpdateAsync(partBatch);
            }

            await transaction.CommitAsync();
            return updated.Adapt<MaterialFeedingDto>();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(int id)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("MaterialFeeding not found.");
        await _repository.DeleteAsync(existing);
    }
}
