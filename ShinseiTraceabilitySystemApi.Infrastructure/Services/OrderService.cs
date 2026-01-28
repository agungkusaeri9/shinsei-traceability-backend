using Mapster;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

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
        private readonly ILogger<OrderService> _logger;


        public OrderService(
            IOrderRepository orderRepository,
            ILineRepository lineRepository,
            IMachineRepository machineRepository,
            ICustomerRepository customerRepository,
            IModelRepository modelRepository,
            IPartRepository partRepository,
            IModelPartRepository modelPartRepository,
            IPCBModelRepository pcbModelRepository,
            ILogger<OrderService> logger)   
        {
            _orderRepository = orderRepository;
            _lineRepository = lineRepository;
            _machineRepository = machineRepository;
            _customerRepository = customerRepository;
            _modelRepository = modelRepository;
            _partRepository = partRepository;
            _modelPartRepository = modelPartRepository;
            _pcbModelRepository = pcbModelRepository;
            _logger = logger;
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

            var partIds = dto.OrderItems
                .Select(x => x.PartId)
                .Distinct()
                .ToList();

            var existingParts = await _partRepository.GetAllAsync(x => partIds.Contains(x.Id));
            var existingPartIds = existingParts.Select(x => x.Id).ToHashSet();

            var missingPartIds = partIds
                .Where(id => !existingPartIds.Contains(id))
                .ToList();

            if (missingPartIds.Any())
            {
                _logger.LogError("CreateByPartAsync failed. Missing parts: {MissingParts}", string.Join(", ", missingPartIds));
                throw new InvalidOperationException(
                    $"Part not found: {string.Join(", ", missingPartIds)}"
                );
            }

            var entity = dto.Adapt<Order>();
            entity.OrderType = "PART";

            var partMap = existingParts.ToDictionary(x => x.Id);
            
            foreach (var item in entity.OrderItems)
            {
                if (!partMap.TryGetValue(item.PartBatchId, out var part))
                    throw new InvalidOperationException($"Part not found: {item.PartBatchId}");

                // if (part.QuantityPerUnit <= 0)
                //     throw new InvalidOperationException(
                //         $"Invalid QuantityPerUnit for Part {part.Id}"
                //     );

                // item.LotQuantity = (int)Math.Ceiling(
                //     (double)item.Quantity / part.QuantityPerUnit
                // );
            }

            var result = await _orderRepository.AddAsync(entity);
            return result.Adapt<OrderDto>();
        }

        public async Task<OrderDto> CreateByModelAsync(OrderCreateByModelDto dto)
        {
            await ValidateOrder(dto);

             if (!await _modelRepository.ExistsAsync(x => x.Id == dto.ModelId))
                throw new InvalidOperationException("Model not found.");

            var modelParts = await _modelPartRepository.GetAllAsync(filter: x => x.ModelId == dto.ModelId, includeProperties: "Part");

            if (modelParts == null || !modelParts.Any())
            {
                _logger.LogError("CreateByModelAsync failed. Model {ModelId} has no parts.", dto.ModelId);
                throw new InvalidOperationException("Model has no parts.");
            }

            var entity = dto.Adapt<Order>();
            entity.OrderType = "MODEL";
            entity.OrderItems = new List<OrderItem>();

            foreach (var modelPart in modelParts)
            {
                var part = modelPart.Part;
                if (part == null) continue; // Should not happen if data integrity is maintained

                // if (part.QuantityPerUnit <= 0)
                //     throw new InvalidOperationException(
                //         $"Invalid QuantityPerUnit for Part {part.Id}"
                //     );

                if (dto.LotQuantity == null) throw new InvalidOperationException("LotQuantity is required.");
                var totalQuantity = dto.LotQuantity.Value * modelPart.Quantity;
                // var lotQuantity = (int)Math.Ceiling((double)totalQuantity / part.QuantityPerUnit);
                var lotQuantity = (int)Math.Ceiling((double)totalQuantity / modelPart.Quantity);

                var orderItem = new OrderItem
                {
                    PartBatchId = part.Id,
                    Quantity = (int)totalQuantity,
                    LotQuantity = lotQuantity
                };

                entity.OrderItems.Add(orderItem);
            }

            var result = await _orderRepository.AddAsync(entity);
            return result.Adapt<OrderDto>();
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
