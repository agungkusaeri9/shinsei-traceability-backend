using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class OrderLotService : IOrderLotService
{
    private readonly IGenericRepository<OrderLot> _orderLotRepository;

    public OrderLotService(IGenericRepository<OrderLot> orderLotRepository)
    {
        _orderLotRepository = orderLotRepository;
    }

    public async Task<PaginatedList<OrderLotDto>> SearchAsync(string? query, int page, int limit)
    {
        var data = await _orderLotRepository.GetPagedAsync(
            page,
            limit,
            filter: x => (string.IsNullOrEmpty(query) || x.LotNumber.Contains(query))
                && x.Orders.Any(o => o.Status != OrderStatus.OrderDelivered),
            orderBy: q => q.OrderBy(x => x.LotNumber)
        );

        var dtoList = data.Items.Select(x => new OrderLotDto
        {
            Id = x.Id,
            LotNumber = x.LotNumber
        }).ToList();

        return new PaginatedList<OrderLotDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<OrderLotProductDto>> GetListProductAsync(string lotNumber)
    {
        var orderLot = await _orderLotRepository.GetByAsync(
            x => x.LotNumber == lotNumber,
            includeProperties: "Orders.Product.Customer");

        if (orderLot == null)
            throw new KeyNotFoundException($"Order lot with number {lotNumber} not found.");

        return orderLot.Orders
            .Where(order => order.Product != null)
            .Select(order => order.Product!)
            .DistinctBy(product => product.Id)
            .Select(product => new OrderLotProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Code = product.Code,
                Description = product.Description,
                CustomerId = product.CustomerId,
                CustomerName = product.Customer?.Name
            })
            .ToList();
    }

    public async Task<int> ResolveOrderLotIdAsync(string? lotNumber)
    {
        if (string.IsNullOrWhiteSpace(lotNumber))
            throw new InvalidOperationException("LotNumber is required.");

        var existing = await _orderLotRepository.GetByAsync(x => x.LotNumber == lotNumber);
        if (existing != null) return existing.Id;

        var created = await _orderLotRepository.AddAsync(new OrderLot { LotNumber = lotNumber });
        return created.Id;
    }

    public async Task<OrderLot?> GetByLotNumberAsync(string lotNumber)
    {
        return await _orderLotRepository.GetByAsync(x => x.LotNumber == lotNumber);
    }
}
