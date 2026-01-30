using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services
{
    public class OrderItemService : IOrderItemService
    {
        private readonly IOrderItemRepository _orderItemRepository;

        public OrderItemService(IOrderItemRepository orderItemRepository)
        {
            _orderItemRepository = orderItemRepository;
        }

        public async Task<PaginatedList<OrderItemDto>> GetAllAsync(OrderItemFilter filter)
        {
            var data = await _orderItemRepository.GetPagedAsync(
                filter.Page,
                filter.Limit,
                filter: x => (!filter.OrderId.HasValue || x.OrderId == filter.OrderId) &&
                             (!filter.PartBatchId.HasValue || x.PartBatchId == filter.PartBatchId),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Order,Part"
            );
            var dtoList = data.Items.Adapt<List<OrderItemDto>>();
            return new PaginatedList<OrderItemDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
        }

        public async Task<List<OrderItemDto>> GetAllWithoutPagination(OrderItemFilter filter)
        {
            var data = await _orderItemRepository.GetAllAsync(
                filter: x => (!filter.OrderId.HasValue || x.OrderId == filter.OrderId) &&
                             (!filter.PartBatchId.HasValue || x.PartBatchId == filter.PartBatchId),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Order,Part"
            );
            return data.Adapt<List<OrderItemDto>>();
        }

        public Task<OrderItemDto> CreateAsync(OrderItemCreateDto dto)
        {
            throw new NotImplementedException();
        }

        public async Task<OrderItemDto> GetByIdAsync(int id)
        {
            var entity = await _orderItemRepository.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("OrderItem not found.");
            return entity.Adapt<OrderItemDto>();
        }

        public async Task<OrderItemDto?> UpdateAsync(int id, OrderItemUpdateDto dto)
        {
             var existing = await _orderItemRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("OrderItem not found.");

            dto.Adapt(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            var updatedEntity = await _orderItemRepository.UpdateAsync(existing);
            return updatedEntity.Adapt<OrderItemDto>();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _orderItemRepository.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("OrderItem not found.");
            await _orderItemRepository.DeleteAsync(existing);
            return true;
        }
    }
}
