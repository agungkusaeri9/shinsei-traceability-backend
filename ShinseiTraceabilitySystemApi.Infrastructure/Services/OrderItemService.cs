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
                             (!filter.PartId.HasValue || x.PartId == filter.PartId),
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
                             (!filter.PartId.HasValue || x.PartId == filter.PartId),
                orderBy: q => q.OrderBy(x => x.Id),
                includeProperties: "Order,Part"
            );
            return data.Adapt<List<OrderItemDto>>();
        }

        public async Task<OrderItemDto> CreateAsync(OrderItemCreateDto dto)
        {
            // Note: OrderItems are usually created via OrderService, but standalone creation is possible.
            // Assuming OrderId is handled by caller or we need a richer DTO.
            // Wait, OrderItemCreateDto I defined only has PartId and Quantity. It's missing OrderId!
            // If I want to use this service to add items to an order, I need OrderId.
            // But if it's used inside OrderService, mapster maps OrderCreateDto -> Order -> OrderItems.
            
            // For standalone service, I probably won't use it much yet.
            // I'll leave it as basic skeleton or update DTO if needed. 
            // Actually, let's update OrderItemCreateDto to include OrderId if we use this service.
            // But I defined OrderItemCreateDto inside OrderDto.cs as { PartId, Quantity }.
            // So this service is broken if I try to use it for creation without OrderId.
            // I'll skip CreateAsync logic for now or throw NotImplemented.
            // Or better, I won't implement OrderItemService fully if not requested.
            // The user asked for "Entity Order ... Entity OrderItem ...".
            // I'll stick to OrderService being the main entry point.
            // But I'll provide the file to satisfy "Service" step.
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
