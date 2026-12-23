using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class OrderLotService : IOrderLotService
{
    private readonly IGenericRepository<OrderLot> _orderLotRepository;
    private readonly IGenericRepository<OrderLotProduct> _orderLotProductRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IGenericRepository<Assy> _assyRepository;

    public OrderLotService(
        IGenericRepository<OrderLot> orderLotRepository,
        IGenericRepository<OrderLotProduct> orderLotProductRepository,
        IOrderRepository orderRepository,
        IGenericRepository<Assy> assyRepository)
    {
        _orderLotRepository = orderLotRepository;
        _orderLotProductRepository = orderLotProductRepository;
        _orderRepository = orderRepository;
        _assyRepository = assyRepository;
    }

    public async Task<PaginatedList<OrderLotListDto>> GetAllAsync(int page, int limit, string? search = null)
    {
        if (page <= 0 || limit <= 0)
            throw new ArgumentException("Page and limit must be greater than zero.");

        search = search?.Trim();

        var data = await _orderLotRepository.GetPagedAsync(
            page,
            limit,
            filter: lot =>
                (string.IsNullOrEmpty(search) || lot.LotNumber.Contains(search)) &&
                lot.OrderPoLots.Any(reference =>
                    reference.Orders.Any(order =>
                        order.Status == OrderStatus.Created ||
                        order.Status == OrderStatus.Partial)),
            orderBy: query => query.OrderByDescending(lot => lot.CreatedAt)
                .ThenByDescending(lot => lot.Id),
            includeProperties: "OrderLotProducts.Product.Customer");

        var items = data.Items.Select(lot => new OrderLotListDto
        {
            Id = lot.Id,
            LotNumber = lot.LotNumber,
            Products = lot.OrderLotProducts.ToProductDtos(),
            CreatedAt = lot.CreatedAt
        }).ToList();

        return new PaginatedList<OrderLotListDto>(items, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<PaginatedList<OrderLotDto>> SearchAsync(string? query, int page, int limit)
    {
        var data = await _orderLotRepository.GetPagedAsync(
            page,
            limit,
            filter: x => (string.IsNullOrEmpty(query) || x.LotNumber.Contains(query))
                && x.OrderPoLots.Any(reference =>
                    reference.Orders.Any(order => order.Status != OrderStatus.OrderDelivered)),
            orderBy: q => q.OrderBy(x => x.LotNumber),
            includeProperties: "OrderPoLots.OrderPO,OrderLotProducts.Product.Customer"
        );

        var dtoList = data.Items.Select(x => new OrderLotDto
        {
            Id = x.Id,
            LotNumber = x.LotNumber,
            Products = x.OrderLotProducts.ToProductDtos(),
            POs = x.OrderPoLots
                .Select(reference => new OrderPOReferenceDto
                {
                    Id = reference.OrderPO.Id,
                    PONumber = reference.OrderPO.PONumber
                })
                .DistinctBy(po => po.Id)
                .ToList()
        }).ToList();

        return new PaginatedList<OrderLotDto>(dtoList, data.Page, data.Limit, data.TotalPages, data.Total);
    }

    public async Task<List<OrderLotProductDto>> GetListProductAsync(string lotNumber)
    {
        var orderLot = await _orderLotRepository.GetByAsync(
            x => x.LotNumber == lotNumber,
            includeProperties: "OrderLotProducts.Product.Customer");

        if (orderLot == null)
            throw new KeyNotFoundException($"Order lot with number {lotNumber} not found.");

        return orderLot.OrderLotProducts.ToProductDtos();
    }

    public async Task<List<OrderLotProductCodeGroupDto>> GetProductsGroupedByCodeAsync(string lotNumber)
    {
        var products = await GetListProductAsync(lotNumber);

        return products
            .GroupBy(product => product.Code, StringComparer.Ordinal)
            .Select(group =>
            {
                var first = group.First();

                return new OrderLotProductCodeGroupDto
                {
                    Code = group.Key,
                    Customer = first.CustomerId.HasValue &&
                        group.All(product => product.CustomerId == first.CustomerId)
                            ? new OrderLotCustomerDto
                            {
                                Id = first.CustomerId.Value,
                                Name = first.CustomerName
                            }
                            : null,
                    Products = group.ToList()
                };
            })
            .ToList();
    }

    public async Task<List<PartHistoryGroupDto>> GetStkHistoryAsync(string lotNumber, int productId)
    {
        if (string.IsNullOrWhiteSpace(lotNumber))
            throw new ArgumentException("LotNumber is required.");
        if (productId <= 0)
            throw new ArgumentException("ProductId must be greater than zero.");

        var lot = await _orderLotRepository.GetByAsync(lot => lot.LotNumber == lotNumber);
        if (lot == null)
            throw new KeyNotFoundException($"Order lot with number {lotNumber} not found.");

        var lotProduct = await _orderLotProductRepository.GetByAsync(reference =>
            reference.OrderLotId == lot.Id && reference.ProductId == productId);
        if (lotProduct == null)
            throw new KeyNotFoundException($"Product {productId} is not linked to lot {lotNumber}.");

        var orders = await _orderRepository.GetAllAsync(
            filter: order => order.OrderPoLot.OrderLotId == lot.Id &&
                order.OrderLotProduct != null && order.OrderLotProduct.ProductId == productId,
            includeProperties: "OrderParts.OrderPartStks.PartBatch.Part,OrderParts.OrderPartStks.PartBatch.PartHistories.Area");
        var orderParts = orders.SelectMany(order => order.OrderParts).ToList();
        var assignedBatches = orderParts.SelectMany(part => part.OrderPartStks)
            .Select(link => link.PartBatch);
        var assyBatches = (await _assyRepository.GetAllAsync(
            filter: assy => assy.LotId == lot.Id && assy.PartBatchId.HasValue,
            includeProperties: "PartBatch.Part,PartBatch.PartHistories.Area"))
            .Select(assy => assy.PartBatch!);

        return assignedBatches.Concat(assyBatches)
            .DistinctBy(batch => batch.Id)
            .OrderBy(batch => batch.Id)
            .Select(batch => new PartHistoryGroupDto
            {
                PartBatchId = batch.Id,
                StkNumber = batch.StkNumber,
                PartNumber = batch.Part?.Name ?? string.Empty,
                InventoryCode = batch.Part?.Code ?? string.Empty,
                Histories = batch.PartHistories.OrderBy(history => history.Id)
                    .Select(history => new PartHistoryItemDto
                    {
                        AreaId = history.AreaId,
                        AreaName = history.Area?.Name,
                        Action = history.Action.ToString(),
                        CreatedAt = history.CreatedAt,
                        UpdatedAt = history.UpdatedAt
                    }).ToList()
            }).ToList();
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

    public async Task<int> ResolveOrderLotProductIdAsync(int lotId, int productId, int? quantity)
    {
        if (lotId <= 0 || productId <= 0)
            throw new ArgumentException("LotId and ProductId must be greater than zero.");

        if (quantity is <= 0)
            throw new ArgumentException("LotQuantity must be greater than zero.");

        var existing = await _orderLotProductRepository.GetByAsync(reference =>
            reference.OrderLotId == lotId && reference.ProductId == productId);
        if (existing != null)
        {
            if (quantity.HasValue && existing.Quantity.HasValue && quantity != existing.Quantity)
            {
                throw new InvalidOperationException(
                    $"Product {productId} in lot {lotId} already has quantity {existing.Quantity}; requested quantity {quantity} conflicts with it.");
            }

            if (quantity.HasValue && !existing.Quantity.HasValue)
            {
                existing.Quantity = quantity;
                existing.UpdatedAt = DateTime.UtcNow;
                await _orderLotProductRepository.UpdateAsync(existing);
            }

            return existing.Id;
        }

        var created = await _orderLotProductRepository.AddAsync(new OrderLotProduct
        {
            OrderLotId = lotId,
            ProductId = productId,
            Quantity = quantity
        });
        return created.Id;
    }

    public async Task<OrderLot?> GetByLotNumberAsync(string lotNumber)
    {
        return await _orderLotRepository.GetByAsync(x => x.LotNumber == lotNumber);
    }
}
