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

    private static OrderLot CreateLot(int id, string lotNumber, DateTime createdAt, params string[] statuses)
    {
        return new OrderLot
        {
            Id = id,
            LotNumber = lotNumber,
            CreatedAt = createdAt,
            OrderPoLots = statuses.Select(status => new OrderPoLot
            {
                Orders = [new Order { Status = status }]
            }).ToList()
        };
    }

    [Fact]
    public async Task GetAllAsync_ReturnsRequestedPageWithProductQuantitiesAndNewestFirstOrdering()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var createdAt = new DateTime(2026, 11, 11, 8, 0, 0);
        var lots = new List<OrderLot>
        {
            CreateLot(1, "LOT-1", createdAt.AddDays(-1), OrderStatus.Created),
            CreateLot(2, "LOT-2", createdAt, OrderStatus.Created),
            CreateLot(3, "LOT-3", createdAt, OrderStatus.Partial),
            CreateLot(4, "LOT-4", createdAt.AddDays(1), OrderStatus.Partial)
        };
        lots[1].OrderLotProducts = [CreateProduct(10, 100), CreateProduct(20, 250)];
        repository.Setup(repo => repo.GetPagedAsync(
                2, 2, It.IsAny<Expression<Func<OrderLot, bool>>>(),
                It.IsAny<Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>>>(),
                "OrderLotProducts.Product.Customer"))
            .ReturnsAsync((int page, int limit, Expression<Func<OrderLot, bool>>? filter,
                Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>> orderBy, string includes) =>
            {
                Assert.NotNull(filter);
                var orderedLots = orderBy(lots.AsQueryable().Where(filter)).ToList();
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
                1, 20, It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>>>(),
                "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new PaginatedList<OrderLot>([], 1, 20, 0, 0));

        var result = await CreateService(repository).GetAllAsync(1, 20);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.Total);
        Assert.Equal(0, result.TotalPages);
        repository.VerifyAll();
    }

    [Theory]
    [InlineData(OrderStatus.Created, true)]
    [InlineData(OrderStatus.Partial, true)]
    [InlineData(OrderStatus.MaterialFeeding, false)]
    [InlineData(OrderStatus.SmtRegister, false)]
    [InlineData(OrderStatus.SmtCompleted, false)]
    [InlineData(OrderStatus.AssyRegister, false)]
    [InlineData(OrderStatus.AssyFinish, false)]
    [InlineData(OrderStatus.OrderDelivered, false)]
    [InlineData(null, false)]
    public async Task GetAllAsync_IncludesOnlyLotsWithCreatedOrPartialOrders(string? status, bool expected)
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var lot = CreateLot(1, "LOT-1", DateTime.UtcNow, status == null ? [] : [status]);
        repository.Setup(repo => repo.GetPagedAsync(
                1, 20,
                It.Is<Expression<Func<OrderLot, bool>>>(filter => filter.Compile()(lot) == expected),
                It.IsAny<Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>>>(),
                "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new PaginatedList<OrderLot>(expected ? [lot] : [], 1, 20, expected ? 1 : 0, expected ? 1 : 0));

        var result = await CreateService(repository).GetAllAsync(1, 20);

        Assert.Equal(expected ? 1 : 0, result.Total);
        Assert.Equal(expected ? 1 : 0, result.Items.Count);
        repository.VerifyAll();
    }

    [Theory]
    [InlineData(null, 4, new[] { 4, 3 })]
    [InlineData("", 4, new[] { 4, 3 })]
    [InlineData("   ", 4, new[] { 4, 3 })]
    [InlineData(" TARGET ", 3, new[] { 3, 2 })]
    [InlineData("OTHER", 1, new[] { 4 })]
    [InlineData("INACTIVE", 0, new int[] { })]
    [InlineData("MISSING", 0, new int[] { })]
    public async Task GetAllAsync_FiltersActiveLotsBySearchBeforePagination(
        string? search, int expectedTotal, int[] expectedIds)
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var createdAt = new DateTime(2026, 11, 11, 8, 0, 0);
        var lots = new[]
        {
            CreateLot(1, "TARGET-1", createdAt.AddDays(-1), OrderStatus.Created),
            CreateLot(2, "TARGET-2", createdAt, OrderStatus.Partial),
            CreateLot(3, "TARGET-3", createdAt, OrderStatus.OrderDelivered, OrderStatus.Created),
            CreateLot(4, "OTHER", createdAt.AddDays(1), OrderStatus.Created),
            CreateLot(5, "TARGET-INACTIVE", createdAt.AddDays(2), OrderStatus.MaterialFeeding),
            CreateLot(6, "TARGET-EMPTY", createdAt.AddDays(3)),
            new OrderLot
            {
                Id = 7, LotNumber = "TARGET-EMPTY-PO", CreatedAt = createdAt.AddDays(4),
                OrderPoLots = [new OrderPoLot()]
            }
        };
        repository.Setup(repo => repo.GetPagedAsync(
                1, 2, It.IsAny<Expression<Func<OrderLot, bool>>>(),
                It.IsAny<Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>>>(),
                "OrderLotProducts.Product.Customer"))
            .ReturnsAsync((int page, int limit, Expression<Func<OrderLot, bool>>? filter,
                Func<IQueryable<OrderLot>, IOrderedQueryable<OrderLot>> orderBy, string includes) =>
            {
                Assert.NotNull(filter);
                var filteredLots = orderBy(lots.AsQueryable().Where(filter)).ToList();
                return new PaginatedList<OrderLot>(
                    filteredLots.Skip((page - 1) * limit).Take(limit).ToList(), page, limit,
                    (int)Math.Ceiling((double)filteredLots.Count / limit), filteredLots.Count);
            });

        var result = await CreateService(repository).GetAllAsync(1, 2, search);

        Assert.Equal(expectedTotal, result.Total);
        Assert.Equal(expectedIds, result.Items.Select(lot => lot.Id));
        Assert.Equal((int)Math.Ceiling((double)expectedTotal / 2), result.TotalPages);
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

    [Fact]
    public async Task GetProductsGroupedByCodeAsync_PreservesEveryProductAndItsMetadataInProductIdOrder()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var first = CreateProduct(10, 100);
        first.Product.Code = "MODEL-Z";
        first.Product.Description = "First variant";
        first.Product.CustomerId = 1;
        first.Product.Customer = new Customer { Id = 1, Name = "Customer A" };
        var second = CreateProduct(30, null);
        second.Product.Code = "MODEL-Z";
        second.Product.Description = "Second variant";
        second.Product.CustomerId = 2;
        second.Product.Customer = new Customer { Id = 2, Name = "Customer B" };
        var differentCode = CreateProduct(20, 250);
        differentCode.Product.Code = "MODEL-A";
        var lot = CreateLot(1, "LOT-1", DateTime.UtcNow, OrderStatus.OrderDelivered);
        lot.OrderLotProducts = [second, differentCode, first];
        repository.Setup(repo => repo.GetByAsync(
                It.Is<Expression<Func<OrderLot, bool>>>(filter => filter.Compile()(lot) &&
                    !filter.Compile()(new OrderLot { LotNumber = "OTHER" })),
                "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(lot);

        var result = await CreateService(repository).GetProductsGroupedByCodeAsync("LOT-1");

        Assert.Equal(new[] { "MODEL-Z", "MODEL-A" }, result.Select(group => group.Code));
        Assert.All(result, group => Assert.Null(group.Customer));
        Assert.Collection(result,
            group =>
            {
                Assert.Equal(new[] { 10, 30 }, group.Products.Select(product => product.Id));
                Assert.Equal(new[] { "Product 10", "Product 30" }, group.Products.Select(product => product.Name));
                Assert.All(group.Products, product => Assert.Equal("MODEL-Z", product.Code));
                Assert.Equal(new int?[] { 100, null }, group.Products.Select(product => product.Quantity));
                Assert.Equal(new[] { "First variant", "Second variant" }, group.Products.Select(product => product.Description));
                Assert.Equal(new int?[] { 1, 2 }, group.Products.Select(product => product.CustomerId));
                Assert.Equal(new[] { "Customer A", "Customer B" }, group.Products.Select(product => product.CustomerName));
            },
            group =>
            {
                var product = Assert.Single(group.Products);
                Assert.Equal(20, product.Id);
                Assert.Equal(250, product.Quantity);
            });
        Assert.Equal(new[] { 30, 20, 10 }, lot.OrderLotProducts.Select(product => product.ProductId));
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(
            result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var firstGroup = json.RootElement[0];
        Assert.Equal(new[] { "code", "customer", "products" }, firstGroup.EnumerateObject().Select(property => property.Name));
        Assert.Equal(JsonValueKind.Null, firstGroup.GetProperty("customer").ValueKind);
        Assert.Equal(30, firstGroup.GetProperty("products")[1].GetProperty("id").GetInt32());
        Assert.Equal(JsonValueKind.Null, firstGroup.GetProperty("products")[1].GetProperty("quantity").ValueKind);
        repository.Verify(repo => repo.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(),
            "OrderLotProducts.Product.Customer"), Times.Once);
        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(2, 2, 2)]
    [InlineData(1, 2, null)]
    [InlineData(1, null, null)]
    [InlineData(null, 1, null)]
    [InlineData(null, null, null)]
    public async Task GetProductsGroupedByCodeAsync_ReturnsOnlyASharedNonNullCustomer(
        int? firstCustomerId, int? secondCustomerId, int? expectedCustomerId)
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var first = CreateProduct(10, 100);
        first.Product.Code = "MODEL-A";
        first.Product.CustomerId = firstCustomerId;
        first.Product.Customer = firstCustomerId.HasValue
            ? new Customer { Id = firstCustomerId.Value, Name = $"Customer {firstCustomerId}" }
            : null;
        var second = CreateProduct(20, 250);
        second.Product.Code = "MODEL-A";
        second.Product.CustomerId = secondCustomerId;
        second.Product.Customer = secondCustomerId.HasValue
            ? new Customer { Id = secondCustomerId.Value, Name = $"Customer {secondCustomerId}" }
            : null;
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new OrderLot { LotNumber = "LOT-1", OrderLotProducts = [second, first] });

        var result = await CreateService(repository).GetProductsGroupedByCodeAsync("LOT-1");

        var group = Assert.Single(result);
        Assert.Equal("MODEL-A", group.Code);
        if (expectedCustomerId.HasValue)
        {
            Assert.NotNull(group.Customer);
            Assert.Equal(expectedCustomerId.Value, group.Customer.Id);
            Assert.Equal($"Customer {expectedCustomerId}", group.Customer.Name);
        }
        else
        {
            Assert.Null(group.Customer);
        }
        Assert.Equal(new[] { 10, 20 }, group.Products.Select(product => product.Id));
        Assert.Equal(new int?[] { 100, 250 }, group.Products.Select(product => product.Quantity));
        Assert.Equal(new[] { firstCustomerId, secondCustomerId }, group.Products.Select(product => product.CustomerId));
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(
            result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var customerJson = json.RootElement[0].GetProperty("customer");
        if (expectedCustomerId.HasValue)
        {
            Assert.Equal(new[] { "id", "name" }, customerJson.EnumerateObject().Select(property => property.Name));
            Assert.Equal(expectedCustomerId.Value, customerJson.GetProperty("id").GetInt32());
            Assert.Equal($"Customer {expectedCustomerId}", customerJson.GetProperty("name").GetString());
        }
        else
        {
            Assert.Equal(JsonValueKind.Null, customerJson.ValueKind);
        }
        repository.VerifyAll();
    }

    [Fact]
    public async Task GetProductsGroupedByCodeAsync_ReturnsCustomerForSingleProduct()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var product = CreateProduct(10, 100);
        product.Product.CustomerId = 1;
        product.Product.Customer = new Customer { Id = 1, Name = "Customer A" };
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new OrderLot { LotNumber = "LOT-1", OrderLotProducts = [product] });

        var result = await CreateService(repository).GetProductsGroupedByCodeAsync("LOT-1");

        var group = Assert.Single(result);
        Assert.NotNull(group.Customer);
        Assert.Equal(1, group.Customer.Id);
        Assert.Equal("Customer A", group.Customer.Name);
        Assert.Equal(10, Assert.Single(group.Products).Id);
        repository.VerifyAll();
    }

    [Theory]
    [InlineData("MODEL-A", 1)]
    [InlineData("model-a", 2)]
    [InlineData("MODEL-A ", 2)]
    public async Task GetProductsGroupedByCodeAsync_UsesExactCaseSensitiveCodes(string secondCode, int expectedGroups)
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var first = CreateProduct(10, 100);
        first.Product.Code = "MODEL-A";
        var second = CreateProduct(20, 200);
        second.Product.Code = secondCode;
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new OrderLot { LotNumber = "LOT-1", OrderLotProducts = [first, second] });

        var result = await CreateService(repository).GetProductsGroupedByCodeAsync("LOT-1");

        Assert.Equal(expectedGroups, result.Count);
        Assert.Equal(new[] { 10, 20 }, result.SelectMany(group => group.Products).Select(product => product.Id));
        Assert.Equal(new int?[] { 100, 200 }, result.SelectMany(group => group.Products).Select(product => product.Quantity));
        repository.VerifyAll();
    }

    [Fact]
    public async Task GetProductsGroupedByCodeAsync_WhenLotHasNoProducts_ReturnsEmptyList()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), "OrderLotProducts.Product.Customer"))
            .ReturnsAsync(new OrderLot { LotNumber = "LOT-1" });

        var result = await CreateService(repository).GetProductsGroupedByCodeAsync("LOT-1");

        Assert.Empty(result);
        repository.VerifyAll();
    }

    [Fact]
    public async Task GetProductsGroupedByCodeAsync_WhenLotDoesNotExist_ThrowsNotFound()
    {
        var repository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), "OrderLotProducts.Product.Customer"))
            .ReturnsAsync((OrderLot?)null);

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            CreateService(repository).GetProductsGroupedByCodeAsync("MISSING"));

        Assert.Equal("Order lot with number MISSING not found.", exception.Message);
        repository.VerifyAll();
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
