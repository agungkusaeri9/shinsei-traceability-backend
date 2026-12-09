using System.Linq.Expressions;
using System.Text.Json;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.Orders;

public class OrderLotServiceTests
{
    private static OrderLotService CreateService(
        Mock<IGenericRepository<OrderLot>>? lots = null,
        Mock<IGenericRepository<OrderLotProduct>>? products = null)
    {
        return new OrderLotService(
            (lots ?? new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict)).Object,
            (products ?? new Mock<IGenericRepository<OrderLotProduct>>(MockBehavior.Strict)).Object,
            new Mock<IOrderRepository>(MockBehavior.Strict).Object,
            new Mock<IGenericRepository<Assy>>(MockBehavior.Strict).Object);
    }

    private static OrderLotProduct CreateProduct(int id, int? quantity)
    {
        return new OrderLotProduct
        {
            Id = id,
            OrderLotId = 1,
            ProductId = id,
            Product = new Product { Id = id, Name = $"Product {id}", Code = $"PRODUCT-{id}" },
            Quantity = quantity
        };
    }

    [Fact]
    public async Task GetAllAsync_ReturnsRequestedPageWithProductQuantitiesAndNewestFirstOrdering()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var createdAt = new DateTime(2026, 11, 11, 8, 0, 0);
        var lots = new List<OrderLot>
        {
            new() { Id = 1, LotNumber = "LOT-1", CreatedAt = createdAt.AddDays(-1) },
            new()
            {
                Id = 2, LotNumber = "LOT-2", CreatedAt = createdAt,
                OrderLotProducts = [CreateProduct(10, 100), CreateProduct(20, 250)]
            },
            new() { Id = 3, LotNumber = "LOT-3", CreatedAt = createdAt },
            new() { Id = 4, LotNumber = "LOT-4", CreatedAt = createdAt.AddDays(1) }
        };
        repository.Setup(repo => repo.GetPagedAsync(
                2, 2, null,
                It.IsAny<Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>>>(),
                "OrderLotProducts.Product.Customer"))
            .ReturnsAsync((int page, int limit, Expression<Func<OrderLot, bool>>? filter,
                Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>> orderBy, string includes) =>
            {
                Assert.Null(filter);
                var orderedLots = orderBy(lots.AsQueryable()).ToList();
                Assert.Equal(new[] { 4, 3, 2, 1 }, orderedLots.Select(lot => lot.Id));
                return new PaginatedList<OrderLot>(orderedLots.Skip(2).Take(2).ToList(), page, limit, 2, 4);
            });

        var result = await CreateService(repository).GetAllAsync(2, 2);

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.Limit);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(4, result.Total);
        Assert.True(result.HasPreviousPage);
        Assert.False(result.HasNextPage);
        Assert.Collection(result.Items,
            item =>
            {
                Assert.Equal(2, item.Id);
                Assert.Equal("LOT-2", item.LotNumber);
                Assert.Equal(new int?[] { 100, 250 }, item.Products.Select(product => product.Quantity));
                Assert.Equal(new[] { 10, 20 }, item.Products.Select(product => product.Id));
                Assert.Equal(createdAt, item.CreatedAt);
            },
            item =>
            {
                Assert.Equal(1, item.Id);
                Assert.Empty(item.Products);
            });
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(
            result.Items[0], new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.Equal(new[] { "id", "lotNumber", "products", "created_at" },
            json.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal(100, json.RootElement.GetProperty("products")[0].GetProperty("quantity").GetInt32());
        Assert.Equal(createdAt, json.RootElement.GetProperty("created_at").GetDateTime());
        repository.VerifyAll();
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public async Task GetAllAsync_RejectsNonPositivePagination(int page, int limit)
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ArgumentException>(() => CreateService(repository).GetAllAsync(page, limit));
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAllAsync_WhenNoLotsExist_ReturnsEmptyPage()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        repository.Setup(repo => repo.GetPagedAsync(
                1, 20, null, It.IsAny<Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>>>(),
                "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new PaginatedList<OrderLot>([], 1, 20, 0, 0));

        var result = await CreateService(repository).GetAllAsync(1, 20);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.Total);
        Assert.Equal(0, result.TotalPages);
        repository.VerifyAll();
    }

    [Fact]
    public async Task SearchAsync_ReturnsProductsAndLinkedPosAndFiltersThroughReferenceOrders()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var lot = new OrderLot
        {
            Id = 1,
            LotNumber = "LOT-1",
            OrderLotProducts = [CreateProduct(10, 100)],
            OrderPoLots =
            [
                new OrderPoLot
                {
                    OrderPO = new OrderPO { Id = 1, PONumber = "PO-1" },
                    Orders = [new Order { Status = OrderStatus.Created }]
                },
                new OrderPoLot
                {
                    OrderPO = new OrderPO { Id = 2, PONumber = "PO-2" },
                    Orders = [new Order { Status = OrderStatus.OrderDelivered }]
                }
            ]
        };
        var deliveredLot = new OrderLot
        {
            LotNumber = "LOT-DELIVERED",
            OrderPoLots = [new OrderPoLot { Orders = [new Order { Status = OrderStatus.OrderDelivered }] }]
        };
        repository.Setup(repo => repo.GetPagedAsync(
                1, 20,
                It.Is<Expression<Func<OrderLot, bool>>>(predicate =>
                    predicate.Compile()(lot) && !predicate.Compile()(deliveredLot)),
                It.IsAny<Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>>>(),
                "OrderPoLots.OrderPO,OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new PaginatedList<OrderLot>([lot], 1, 20, 1, 1));

        var result = await CreateService(repository).SearchAsync("LOT", 1, 20);

        var item = Assert.Single(result.Items);
        Assert.Equal("LOT-1", item.LotNumber);
        Assert.Equal(100, Assert.Single(item.Products).Quantity);
        Assert.Equal(new[] { "PO-1", "PO-2" }, item.POs.Select(po => po.PONumber));
    }

    [Fact]
    public async Task GetListProductAsync_ReturnsEachProductOnceWithItsOwnQuantity()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new OrderLot
            {
                LotNumber = "LOT-1",
                OrderLotProducts = [CreateProduct(20, 250), CreateProduct(10, 100), CreateProduct(30, null)]
            });

        var result = await CreateService(repository).GetListProductAsync("LOT-1");

        Assert.Equal(new[] { 10, 20, 30 }, result.Select(product => product.Id));
        Assert.Equal(new int?[] { 100, 250, null }, result.Select(product => product.Quantity));
    }

    [Fact]
    public async Task GetListProductAsync_WhenLotDoesNotExist_ThrowsNotFound()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), "OrderLotProducts.Product.Customer"))
            .ReturnsAsync((OrderLot?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => CreateService(repository).GetListProductAsync("MISSING"));
    }

    [Theory]
    [InlineData(null, 100, 100, true)]
    [InlineData(100, 100, 100, false)]
    [InlineData(100, null, 100, false)]
    [InlineData(null, null, null, false)]
    public async Task ResolveOrderLotProductIdAsync_PreservesOrInitializesQuantity(
        int? existingQuantity, int? requestedQuantity, int? expectedQuantity, bool shouldUpdate)
    {
        var repository = new Mock<IGenericRepository<OrderLotProduct>>(MockBehavior.Strict);
        var reference = CreateProduct(10, existingQuantity);
        repository.Setup(repo => repo.GetByAsync(
                It.Is<Expression<Func<OrderLotProduct, bool>>>(predicate =>
                    predicate.Compile()(reference) && !predicate.Compile()(CreateProduct(20, 250))),
                It.IsAny<string>()))
            .ReturnsAsync(reference);
        if (shouldUpdate)
            repository.Setup(repo => repo.UpdateAsync(reference)).ReturnsAsync(reference);

        var id = await CreateService(products: repository).ResolveOrderLotProductIdAsync(1, 10, requestedQuantity);

        Assert.Equal(10, id);
        Assert.Equal(expectedQuantity, reference.Quantity);
        repository.Verify(repo => repo.UpdateAsync(It.IsAny<OrderLotProduct>()),
            shouldUpdate ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task ResolveOrderLotProductIdAsync_RejectsConflictingQuantityForSameProduct()
    {
        var repository = new Mock<IGenericRepository<OrderLotProduct>>(MockBehavior.Strict);
        var reference = CreateProduct(10, 100);
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLotProduct, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(reference);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService(products: repository).ResolveOrderLotProductIdAsync(1, 10, 200));

        Assert.Contains("conflicts", exception.Message);
        Assert.Equal(100, reference.Quantity);
        repository.Verify(repo => repo.UpdateAsync(It.IsAny<OrderLotProduct>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ResolveOrderLotProductIdAsync_RejectsNonPositiveQuantity(int quantity)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().ResolveOrderLotProductIdAsync(1, 10, quantity));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(100)]
    public async Task ResolveOrderLotProductIdAsync_NewReferenceStoresQuantity(int? quantity)
    {
        var repository = new Mock<IGenericRepository<OrderLotProduct>>(MockBehavior.Strict);
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLotProduct, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((OrderLotProduct?)null);
        repository.Setup(repo => repo.AddAsync(It.Is<OrderLotProduct>(reference =>
                reference.OrderLotId == 1 && reference.ProductId == 10 && reference.Quantity == quantity)))
            .ReturnsAsync((OrderLotProduct reference) => { reference.Id = 1; return reference; });

        var id = await CreateService(products: repository).ResolveOrderLotProductIdAsync(1, 10, quantity);

        Assert.Equal(1, id);
        repository.VerifyAll();
    }

    [Fact]
    public async Task ResolveOrderLotProductIdAsync_DifferentProductsInSameLotKeepIndependentQuantities()
    {
        var repository = new Mock<IGenericRepository<OrderLotProduct>>(MockBehavior.Strict);
        var references = new List<OrderLotProduct>();
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLotProduct, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<OrderLotProduct, bool>> predicate, string includes) =>
                references.SingleOrDefault(predicate.Compile()));
        repository.Setup(repo => repo.AddAsync(It.IsAny<OrderLotProduct>()))
            .ReturnsAsync((OrderLotProduct reference) =>
            {
                reference.Id = references.Count + 1;
                references.Add(reference);
                return reference;
            });
        var service = CreateService(products: repository);

        var first = await service.ResolveOrderLotProductIdAsync(1, 10, 100);
        var second = await service.ResolveOrderLotProductIdAsync(1, 20, 250);
        var reused = await service.ResolveOrderLotProductIdAsync(1, 10, 100);
        var otherLot = await service.ResolveOrderLotProductIdAsync(2, 10, 300);

        Assert.Equal(first, reused);
        Assert.NotEqual(first, second);
        Assert.NotEqual(first, otherLot);
        Assert.Equal(new int?[] { 100, 250, 300 }, references.Select(reference => reference.Quantity));
        repository.Verify(repo => repo.AddAsync(It.IsAny<OrderLotProduct>()), Times.Exactly(3));
    }

    [Fact]
    public async Task ResolveOrderLotIdAsync_NewLotStoresNumberWithoutProductQuantity()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((OrderLot?)null);
        repository.Setup(repo => repo.AddAsync(It.Is<OrderLot>(lot => lot.LotNumber == "LOT-1")))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        Assert.Equal(1, await CreateService(repository).ResolveOrderLotIdAsync("LOT-1"));
        repository.VerifyAll();
    }
}
