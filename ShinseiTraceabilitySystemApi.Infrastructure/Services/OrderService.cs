using Mapster;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ILineRepository _lineRepository;
        private readonly IMachineRepository _machineRepository;
        private readonly ICustomerRepository _customerRepository;
        private readonly IModelRepository _modelRepository;
        private readonly IPartRepository _partRepository;
        private readonly IModelPartRepository _modelPartRepository;
        private readonly IPCBModelRepository _pcbModelRepository;
        private readonly IPartBatchRepository _partBatchRepository;
        private readonly ILogger<OrderService> _logger;
        private readonly AppDbContext _dbContext;


        public OrderService(
            IOrderRepository orderRepository,
            ILineRepository lineRepository,
            IMachineRepository machineRepository,
            ICustomerRepository customerRepository,
            IModelRepository modelRepository,
            IPartRepository partRepository,
            IModelPartRepository modelPartRepository,
            IPCBModelRepository pcbModelRepository,
            IPartBatchRepository partBatchRepository,
            ILogger<OrderService> logger,
            AppDbContext dbContext)   
        {
            _orderRepository = orderRepository;
            _lineRepository = lineRepository;
            _machineRepository = machineRepository;
            _customerRepository = customerRepository;
            _modelRepository = modelRepository;
            _partRepository = partRepository;
            _modelPartRepository = modelPartRepository;
            _pcbModelRepository = pcbModelRepository;
            _partBatchRepository = partBatchRepository;
            _logger = logger;
            _dbContext = dbContext;
        }

        public async Task<PaginatedList<OrderDto>> GetAllAsync(OrderFilter filter)
        {
            var data = await _orderRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x => (string.IsNullOrEmpty(filter.Search) || x.OrderNumber.Contains(filter.Search) || x.PONumber.Contains(filter.Search)) &&
                             (!filter.CustomerId.HasValue || x.CustomerId == filter.CustomerId) &&
                             (!filter.ModelId.HasValue || x.ModelId == filter.ModelId) &&
                             (!filter.LineId.HasValue || x.LineId == filter.LineId) &&
                             (!filter.MachineId.HasValue || x.MachineId == filter.MachineId) &&
                             (!filter.DateFrom.HasValue || x.Date >= filter.DateFrom) &&
                             (!filter.DateTo.HasValue || x.Date <= filter.DateTo) &&
                             (string.IsNullOrEmpty(filter.PONumber) || x.PONumber.Contains(filter.PONumber)) &&
                             (string.IsNullOrEmpty(filter.OrderNumber) || x.OrderNumber.Contains(filter.OrderNumber)),
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                includeProperties: "Customer,Model,Line,Machine,OrderItems,OrderItems.Part,PCBModel"
            );
            var dtoList = data.Items.Adapt<List<OrderDto>>();
            return new PaginatedList<OrderDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<OrderDto>> GetAllWithoutPagination(OrderFilter filter)
        {
            var data = await _orderRepository.GetAllAsync(
                filter: x => (string.IsNullOrEmpty(filter.Search) || x.OrderNumber.Contains(filter.Search) || x.PONumber.Contains(filter.Search)) &&
                             (!filter.CustomerId.HasValue || x.CustomerId == filter.CustomerId) &&
                             (!filter.ModelId.HasValue || x.ModelId == filter.ModelId) &&
                             (!filter.LineId.HasValue || x.LineId == filter.LineId) &&
                             (!filter.MachineId.HasValue || x.MachineId == filter.MachineId) &&
                             (!filter.DateFrom.HasValue || x.Date >= filter.DateFrom) &&
                             (!filter.DateTo.HasValue || x.Date <= filter.DateTo) &&
                             (string.IsNullOrEmpty(filter.PONumber) || x.PONumber.Contains(filter.PONumber)) &&
                             (string.IsNullOrEmpty(filter.OrderNumber) || x.OrderNumber.Contains(filter.OrderNumber)),
                orderBy: q => q.OrderByDescending(x => x.CreatedAt),
                includeProperties: "Customer,Model,Line,Machine,OrderItems,OrderItems.Part,PCBModel"
            );
            return data.Adapt<List<OrderDto>>();
        }

        private async Task ValidateOrder(OrderCreateDto dto)
        {
             if (await _orderRepository.ExistsAsync(x => x.OrderNumber == dto.OrderNumber))
                throw new InvalidOperationException("OrderNumber already exists.");

            if (!await _lineRepository.ExistsAsync(x => x.Id == dto.LineId))
                throw new InvalidOperationException("Line not found.");

            if (!await _machineRepository.ExistsAsync(x => x.Id == dto.MachineId))
                throw new InvalidOperationException("Machine not found.");

            if (!await _customerRepository.ExistsAsync(x => x.Id == dto.CustomerId))
                throw new InvalidOperationException("Customer not found.");

            if (!await _pcbModelRepository.ExistsAsync(x => x.Id == dto.PCBModelId))
                throw new InvalidOperationException("PCBModel not found.");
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

            var existingPartBatches = await _partBatchRepository.GetAllAsync(x => partBatchIds.Contains(x.Id));
            var existingPartBatchIds = existingPartBatches.Select(x => x.Id).ToHashSet();

            var missingPartBatchIds = partBatchIds
                .Where(id => !existingPartBatchIds.Contains(id))
                .ToList();

            if (missingPartBatchIds.Any())
            {
                _logger.LogError("CreateByPartAsync failed. Missing part batches: {MissingPartBatches}", string.Join(", ", missingPartBatchIds));
                throw new InvalidOperationException(
                    $"Part batch not found: {string.Join(", ", missingPartBatchIds)}"
                );
            }

            var entity = dto.Adapt<Order>();
            entity.OrderType = "PART";

            // Manually map PartId from DTO to PartBatchId in Entity for OrderItems
            // This assumes dto.OrderItems and entity.OrderItems are in the same order
            var partMap = existingPartBatches.ToDictionary(x => x.Id);
            
            foreach (var item in entity.OrderItems)
            {
                if (!partMap.TryGetValue(item.PartBatchId, out var part))
                    throw new InvalidOperationException($"Part not found: {item.PartBatchId}");

                item.Quantity = part.Quantity;
            }

            var result = await _orderRepository.AddAsync(entity);
            return result.Adapt<OrderDto>();
        }

        public async Task<OrderDto> CreateByModelAsync(OrderCreateByModelDto dto)
        {
            await ValidateOrder(dto);

            var model = await _modelRepository.GetByAsync(x => x.Id == dto.ModelId);

            if (model == null)
                throw new InvalidOperationException($"Model with ID {dto.ModelId} not found.");

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                // 1. Ambil kebutuhan part per model
                var modelParts = await _modelPartRepository.GetAllAsync(
                    filter: x => x.ModelId == dto.ModelId,
                    orderBy: q => q.OrderBy(x => x.Id),
                    trackChanges: false
                );

                if (!modelParts.Any())
                    throw new KeyNotFoundException(
                        $"Model with ID {dto.ModelId} does not have any parts."
                    );

                // 2. Hitung total kebutuhan per part
                var requiredMap = modelParts.ToDictionary(
                    x => x.PartId,
                    x => x.Quantity * dto.LotQuantity
                );

                var partIds = requiredMap.Keys.ToList();

                // 3. Ambil batch part yang available (FIFO)
                var partBatches = await _partBatchRepository.GetAllAsync(
                    filter: x =>
                        partIds.Contains(x.PartId) &&
                        x.Status == "AVAILABLE",
                    orderBy: q => q.OrderBy(x => x.StkNumber),
                    trackChanges: true // WAJIB true karena akan di-update
                );

                if (!partBatches.Any())
                    throw new InvalidOperationException(
                        $"Model with ID {dto.ModelId} does not have any available part batches."
                    );

                // 4. Penampung hasil
                var collectedMap = partIds.ToDictionary(id => id, _ => 0);
                var selectedPartBatches = new List<PartBatch>();

                // 5. Seleksi batch + reservasi stok
                foreach (var batch in partBatches)
                {
                    if (!requiredMap.ContainsKey(batch.PartId))
                        continue;

                    if (collectedMap[batch.PartId] >= requiredMap[batch.PartId])
                        continue;

                    collectedMap[batch.PartId] += batch.Quantity;

                    // Contoh: langsung reserve batch
                    batch.Status = "RESERVED";
                    batch.UpdatedAt = DateTime.UtcNow;

                    selectedPartBatches.Add(batch);
                }

                // 6. Validasi stok cukup
                var notEnoughPartIds = requiredMap
                    .Where(x => collectedMap[x.Key] < x.Value)
                    .Select(x => x.Key)
                    .ToList();

                if (notEnoughPartIds.Any())
                    throw new InvalidOperationException(
                        $"Not enough quantity for parts with IDs: {string.Join(", ", notEnoughPartIds)}"
                    );

                // 7. Buat Order
                var order = dto.Adapt<Order>();
                order.OrderType = "MODEL";
                order.OrderItems = new List<OrderItem>();

                foreach (var batch in selectedPartBatches)
                {
                    order.OrderItems.Add(new OrderItem
                    {
                        PartBatchId = batch.Id,
                        Quantity = batch.Quantity
                    });
                }

                await _orderRepository.AddAsync(order);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return order.Adapt<OrderDto>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateByModelAsync failed for ModelId: {ModelId}", dto.ModelId);
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDto> GetByIdAsync(int id)
        {
            var data = await _orderRepository.GetAllAsync(x => x.Id == id, includeProperties: "Customer,Model,Line,Machine,OrderItems,OrderItems.Part");
            var entity = data.FirstOrDefault();
            if (entity == null) throw new KeyNotFoundException("Order not found.");
            return entity.Adapt<OrderDto>();
        }

        public async Task<OrderDto?> UpdateAsync(int id, OrderUpdateDto dto)
        {
            var existing = await _orderRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Order not found.");

            var duplicate = await _orderRepository.GetByAsync(x => x.OrderNumber == dto.OrderNumber && x.Id != id);
            if (duplicate != null)
                throw new InvalidOperationException("Order with this OrderNumber already exists.");

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            var updatedEntity = await _orderRepository.UpdateAsync(existing);
            return updatedEntity.Adapt<OrderDto>();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _orderRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Order not found.");
            await _orderRepository.DeleteAsync(existing);
            return true;
        }
    }
}
