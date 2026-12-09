using Mapster;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class OrderPOService : IOrderPOService
{
    private readonly IGenericRepository<OrderPO> _orderPORepository;

    public OrderPOService(IGenericRepository<OrderPO> orderPORepository)
    {
        _orderPORepository = orderPORepository;
    }

    public async Task<PaginatedList<OrderPODto>> SearchAsync(string? query, int page, int limit)
    {
        var data = await _orderPORepository.GetPagedAsync(
            page,
            limit,
            filter: po =>
                (string.IsNullOrEmpty(query) || po.PONumber.Contains(query)) &&
                po.OrderPoLots.Any(reference =>
                    reference.Orders.Any(order => order.Status != OrderStatus.OrderDelivered)),
            orderBy: queryable => queryable.OrderBy(po => po.PONumber),
            includeProperties: "OrderPoLots.OrderLot.OrderLotProducts.Product.Customer"
        );

        var dtoList = data.Items.Select(ToDto).ToList();

        return new PaginatedList<OrderPODto>(
            dtoList,
            data.Page,
            data.Limit,
            data.TotalPages,
            data.Total
        );
    }

    public async Task<PaginatedList<OrderPODto>> GetAllAsync(BaseFilter filter)
    {
        var data = await _orderPORepository.GetPagedAsync(
            filter.Page,
            filter.Limit,
            filter: x => string.IsNullOrEmpty(filter.Search) || x.PONumber.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "OrderPoLots.OrderLot.OrderLotProducts.Product.Customer"
        );
        var dtoList = data.Items.Select(ToDto).ToList();
        return new PaginatedList<OrderPODto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<OrderPODto>> GetAllWithoutPagination(BaseFilter filter)
    {
        var data = await _orderPORepository.GetAllAsync(
            filter: x => string.IsNullOrEmpty(filter.Search) || x.PONumber.Contains(filter.Search),
            orderBy: q => q.OrderBy(x => x.Id),
            includeProperties: "OrderPoLots.OrderLot.OrderLotProducts.Product.Customer"
        );
        return data.Select(ToDto).ToList();
    }

    public async Task<OrderPODto> GetByIdAsync(int id)
    {
        var entity = await _orderPORepository.GetByAsync(
            x => x.Id == id,
            includeProperties: "OrderPoLots.OrderLot.OrderLotProducts.Product.Customer");
        if (entity == null) throw new KeyNotFoundException("Order PO not found.");
        return ToDto(entity);
    }

    public async Task<OrderPODto> CreateAsync(OrderPOCreateDto dto)
    {
        var entity = dto.Adapt<OrderPO>();
        var check = await _orderPORepository.GetByAsync(x => x.PONumber == entity.PONumber);
        if (check != null) throw new InvalidCastException("Order PO already exists.");

        var saved = await _orderPORepository.AddAsync(entity);
        return ToDto(saved);
    }

    public async Task<OrderPODto?> UpdateAsync(int id, OrderPOUpdateDto dto)
    {
        var existing = await _orderPORepository.GetByAsync(
            x => x.Id == id,
            includeProperties: "OrderPoLots.OrderLot.OrderLotProducts.Product.Customer");
        if (existing == null) throw new KeyNotFoundException("Order PO not found.");

        var duplicate = await _orderPORepository.GetByAsync(x => x.PONumber == dto.PONumber && x.Id != id);
        if (duplicate != null) throw new InvalidOperationException("Order PO with this PONumber already exists.");

        dto.Adapt(existing);
        existing.UpdatedAt = DateTime.UtcNow;
        var updated = await _orderPORepository.UpdateAsync(existing);
        return ToDto(updated);
    }

    private static OrderPODto ToDto(OrderPO po)
    {
        return new OrderPODto
        {
            Id = po.Id,
            PONumber = po.PONumber,
            Lots = po.OrderPoLots
                .Select(reference => new OrderLotReferenceDto
                {
                    Id = reference.OrderLot.Id,
                    LotNumber = reference.OrderLot.LotNumber,
                    Products = reference.OrderLot.OrderLotProducts.ToProductDtos()
                })
                .DistinctBy(lot => lot.Id)
                .ToList(),
            CreatedAt = po.CreatedAt,
            UpdatedAt = po.UpdatedAt
        };
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _orderPORepository.GetByIdAsync(id);
        if (existing == null) throw new KeyNotFoundException("Order PO not found.");
        await _orderPORepository.DeleteAsync(existing);
        return true;
    }
}
