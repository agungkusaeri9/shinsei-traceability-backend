using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;
using DomainArea = ShinseiTraceabilitySystemApi.Domain.Entites.Area;

namespace ShinseiTraceabilitySystemApi.Tests.Orders;

public class OrderLotHistoryTests
{
    private readonly Mock<IGenericRepository<OrderLot>> _lotRepository = new(MockBehavior.Strict);
    private readonly Mock<IGenericRepository<OrderLotProduct>> _productRepository = new(MockBehavior.Strict);
    private readonly Mock<IOrderRepository> _orderRepository = new(MockBehavior.Strict);
    private readonly Mock<IGenericRepository<Assy>> _assyRepository = new(MockBehavior.Strict);
    private readonly List<Assy> _assys = [];
    private readonly List<OrderLot> _lots = [new OrderLot { Id = 1, LotNumber = "LOT-1" }];
    private readonly List<OrderLotProduct> _products = [new OrderLotProduct { Id = 1, OrderLotId = 1, ProductId = 10 }];
    private readonly List<Order> _orders = [CreateOrder(1, 10, 101)];
    private readonly OrderLotService _service;

    public OrderLotHistoryTests()
    {
        _lotRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<OrderLot, bool>> predicate, string includes) =>
                _lots.FirstOrDefault(predicate.Compile()));
        _productRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderLotProduct, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<OrderLotProduct, bool>> predicate, string includes) =>
                _products.FirstOrDefault(predicate.Compile()));
        _orderRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                "OrderParts.OrderPartStks.PartBatch.Part,OrderParts.OrderPartStks.PartBatch.PartHistories.Area", false))
            .ReturnsAsync((Expression<Func<Order, bool>> predicate,
                Func<IQueryable<Order>, IOrderedQueryable<Order>> orderBy, string includes, bool tracking) =>
                _orders.Where(predicate.Compile()).ToList());
        _assyRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Assy, bool>>>(),
                It.IsAny<Func<IQueryable<Assy>, IOrderedQueryable<Assy>>>(),
                "PartBatch.Part,PartBatch.PartHistories.Area", false))
            .ReturnsAsync((Expression<Func<Assy, bool>> predicate,
                Func<IQueryable<Assy>, IOrderedQueryable<Assy>> orderBy, string includes, bool tracking) =>
                _assys.Where(predicate.Compile()).ToList());
        _service = new OrderLotService(_lotRepository.Object, _productRepository.Object,
            _orderRepository.Object, _assyRepository.Object);
    }

    private static Order CreateOrder(int lotId, int? productId, int partId)
    {
        return new Order
        {
            OrderPoLot = new OrderPoLot { OrderLotId = lotId },
            OrderLotProduct = productId.HasValue ? new OrderLotProduct { ProductId = productId.Value } : null,
            OrderParts = [new OrderParts { PartId = partId }]
        };
    }

    private static PartBatch CreateBatch(int id, int partId = 101)
    {
        var date = new DateTime(2026, 11, 20);
        return new PartBatch
        {
            Id = id, PartId = partId, StkNumber = $"STK-{id}", Status = "USED",
            Part = new Part { Id = partId, Code = $"PART-{partId}", Name = $"Part {partId}" },
            PartHistories =
            [
                new PartHistory
                {
                    Id = 20, AreaId = 4, Area = new DomainArea { Id = 4, Name = "Assembly" },
                    Action = PartBatchHistoryAction.Finish, CreatedAt = date.AddDays(-1), UpdatedAt = date
                },
                new PartHistory
                {
                    Id = 5, AreaId = 3, Area = new DomainArea { Id = 3, Name = "SMT" },
                    Action = PartBatchHistoryAction.Register, CreatedAt = date, UpdatedAt = date
                },
                new PartHistory
                {
                    Id = 1, AreaId = 2, Area = new DomainArea { Id = 2, Name = "Warehouse 2" },
                    Action = PartBatchHistoryAction.Acceptance, CreatedAt = date, UpdatedAt = date
                }
            ]
        };
    }

    [Fact]
    public async Task GetStkHistoryAsync_ReturnsDeduplicatedAssignedAndAssemblyBatchesWithFullTimelines()
    {
        var assigned = CreateBatch(30);
        foreach (var batch in new[] { assigned, CreateBatch(10), CreateBatch(20) })
        {
            _orders[0].OrderParts.Single().OrderPartStks.Add(new OrderPartStk
            {
                PartBatchId = batch.Id, PartBatch = batch
            });
        }
        var additionalOrder = CreateOrder(1, 10, 101);
        additionalOrder.OrderParts.Single().OrderPartStks.Add(new OrderPartStk
        {
            PartBatchId = assigned.Id, PartBatch = assigned
        });
        _orders.Add(additionalOrder);
        var fed = CreateBatch(40);
        _orders[0].MaterialFeedings.Add(new MaterialFeeding
        {
            MaterialFeedingItems =
            [
                new MaterialFeedingItem { PartBatchId = fed.Id, PartBatch = fed },
                new MaterialFeedingItem { PartBatchId = assigned.Id, PartBatch = assigned }
            ]
        });
        var assemblyBatch = CreateBatch(50);
        _assys.Add(new Assy { LotId = 1, PartBatchId = assemblyBatch.Id, PartBatch = assemblyBatch, UserId = 42 });
        _assys.Add(new Assy { LotId = 1, PartBatchId = assigned.Id, PartBatch = assigned, UserId = 42 });

        var result = await _service.GetStkHistoryAsync("LOT-1", 10);

        Assert.Equal(new[] { 10, 20, 30, 50 }, result.Select(group => group.PartBatchId));
        Assert.All(result, group =>
        {
            Assert.Equal($"STK-{group.PartBatchId}", group.StkNumber);
            Assert.Equal("PART-101", group.InventoryCode);
            Assert.Equal("Part 101", group.PartNumber);
            Assert.Equal(new[] { "Acceptance", "Register", "Finish" }, group.Histories.Select(history => history.Action));
            Assert.Equal(new[] { 2, 3, 4 }, group.Histories.Select(history => history.AreaId));
            Assert.Equal(new[] { "Warehouse 2", "SMT", "Assembly" }, group.Histories.Select(history => history.AreaName));
            Assert.True(group.Histories[1].CreatedAt > group.Histories[2].CreatedAt);
            Assert.All(group.Histories, history => Assert.Equal(new DateTime(2026, 11, 20), history.UpdatedAt));
        });
        Assert.Equal(3, _orders[0].OrderParts.Single().OrderPartStks.Count);
        Assert.Single(additionalOrder.OrderParts.Single().OrderPartStks);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task GetStkHistoryAsync_ExcludesOtherLotsProductsAndUnrelatedParts()
    {
        var otherProductOrder = CreateOrder(1, 20, 101);
        var otherLotOrder = CreateOrder(2, 10, 101);
        var productlessOrder = CreateOrder(1, null, 101);
        foreach (var order in new[] { otherProductOrder, otherLotOrder, productlessOrder })
        {
            var batch = CreateBatch(99, order.OrderParts.Single().PartId);
            order.OrderParts.Single().OrderPartStks.Add(new OrderPartStk { PartBatchId = batch.Id, PartBatch = batch });
            order.MaterialFeedings.Add(new MaterialFeeding
            {
                MaterialFeedingItems = [new MaterialFeedingItem { PartBatchId = batch.Id, PartBatch = batch }]
            });
            _orders.Add(order);
        }
        var unrelatedBatch = CreateBatch(50, 202);
        _orders[0].MaterialFeedings.Add(new MaterialFeeding
        {
            MaterialFeedingItems = [new MaterialFeedingItem { PartBatchId = unrelatedBatch.Id, PartBatch = unrelatedBatch }]
        });

        var result = await _service.GetStkHistoryAsync("LOT-1", 10);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetStkHistoryAsync_ExcludesFeedingOnlyBatchAndDeduplicatesRegisteredBatch(bool registered)
    {
        var batch = CreateBatch(10);
        _orders[0].MaterialFeedings.Add(new MaterialFeeding
        {
            MaterialFeedingItems = [new MaterialFeedingItem { PartBatchId = batch.Id, PartBatch = batch }]
        });
        if (registered)
        {
            _orders[0].OrderParts.Single().OrderPartStks.Add(new OrderPartStk { PartBatchId = batch.Id, PartBatch = batch });
        }

        var result = await _service.GetStkHistoryAsync("LOT-1", 10);

        if (registered)
        {
            var group = Assert.Single(result);
            Assert.Equal(batch.Id, group.PartBatchId);
            Assert.Equal(3, group.Histories.Count);
        }
        else
        {
            Assert.Empty(result);
        }
        Assert.Equal(registered ? 1 : 0, _orders[0].OrderParts.Single().OrderPartStks.Count);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task GetStkHistoryAsync_WhenDifferentBatchIsRegistered_ExcludesOriginalFedBatch()
    {
        var fedBatch = CreateBatch(1);
        fedBatch.StkNumber = "STK0001";
        var registeredBatch = CreateBatch(2);
        registeredBatch.StkNumber = "STK0002";
        _orders[0].MaterialFeedings.Add(new MaterialFeeding
        {
            MaterialFeedingItems = [new MaterialFeedingItem { PartBatchId = fedBatch.Id, PartBatch = fedBatch }]
        });
        _orders[0].OrderParts.Single().OrderPartStks.Add(new OrderPartStk
        {
            PartBatchId = registeredBatch.Id, PartBatch = registeredBatch
        });

        var group = Assert.Single(await _service.GetStkHistoryAsync("LOT-1", 10));

        Assert.Equal(registeredBatch.Id, group.PartBatchId);
        Assert.Equal("STK0002", group.StkNumber);
        Assert.Equal(3, group.Histories.Count);
        Assert.Equal(fedBatch.Id, Assert.Single(_orders[0].MaterialFeedings.Single().MaterialFeedingItems).PartBatchId);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task GetStkHistoryAsync_IncludesLinkedBatchWithoutAnyHistory()
    {
        var batch = CreateBatch(10);
        batch.PartHistories.Clear();
        _orders[0].OrderParts.Single().OrderPartStks.Add(new OrderPartStk { PartBatchId = batch.Id, PartBatch = batch });

        var result = await _service.GetStkHistoryAsync("LOT-1", 10);

        var group = Assert.Single(result);
        Assert.Equal(batch.Id, group.PartBatchId);
        Assert.Empty(group.Histories);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetStkHistoryAsync_IsolatesProductsSharingTheSameLotAndPart(bool secondProductRegistered)
    {
        var firstBatch = CreateBatch(1);
        var secondBatch = CreateBatch(2);
        _orders[0].OrderParts.Single().OrderPartStks.Add(new OrderPartStk
        {
            PartBatchId = firstBatch.Id, PartBatch = firstBatch
        });
        _products.Add(new OrderLotProduct { Id = 2, OrderLotId = 1, ProductId = 20 });
        var secondOrder = CreateOrder(1, 20, 101);
        _orders.Add(secondOrder);
        if (secondProductRegistered)
        {
            secondOrder.OrderParts.Single().OrderPartStks.Add(new OrderPartStk
            {
                PartBatchId = secondBatch.Id, PartBatch = secondBatch
            });
        }

        var firstResult = await _service.GetStkHistoryAsync("LOT-1", 10);
        var secondResult = await _service.GetStkHistoryAsync("LOT-1", 20);

        Assert.Equal(firstBatch.Id, Assert.Single(firstResult).PartBatchId);
        if (secondProductRegistered)
            Assert.Equal(secondBatch.Id, Assert.Single(secondResult).PartBatchId);
        else
            Assert.Empty(secondResult);
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task GetStkHistoryAsync_KeepsSmtProductSpecificButIncludesLotWideAssembly(
        bool firstProductAssigned, bool includeAssembly)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new AppDbContext(options);
        var lot = _lots.Single();
        var poLot = new OrderPoLot
        {
            OrderLot = lot, OrderPO = new OrderPO { PONumber = "PO-1" }
        };
        var batch = CreateBatch(1);
        var orders = new List<Order>();
        foreach (var productId in new[] { 10, 20 })
        {
            var order = CreateOrder(lot.Id, productId, batch.PartId);
            order.OrderNumber = $"ORDER-{productId}";
            order.OrderType = "PRODUCT";
            order.OrderPoLot = poLot;
            order.OrderLotProduct = new OrderLotProduct
            {
                OrderLot = lot,
                Product = new Product { Id = productId, Name = $"Product {productId}", Code = $"PRODUCT-{productId}" }
            };
            order.OrderParts.Single().Part = batch.Part;
            if (productId == 10 && firstProductAssigned)
            {
                order.OrderParts.Single().OrderPartStks.Add(new OrderPartStk
                {
                    PartBatchId = batch.Id, PartBatch = batch
                });
            }
            orders.Add(order);
        }
        context.Orders.AddRange(orders);
        context.Smts.Add(new Smt
        {
            Lot = lot, PartBatchId = batch.Id, PartBatch = batch, UserId = 42, ProductSelect = string.Empty
        });
        if (includeAssembly)
            context.Assys.Add(new Assy { OrderLot = lot, PartBatchId = batch.Id, PartBatch = batch, UserId = 42 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var service = new OrderLotService(new GenericRepository<OrderLot>(context),
            new GenericRepository<OrderLotProduct>(context), new OrderRepository(context),
            new GenericRepository<Assy>(context));

        var firstResult = await service.GetStkHistoryAsync(lot.LotNumber, 10);
        var secondResult = await service.GetStkHistoryAsync(lot.LotNumber, 20);

        if (firstProductAssigned || includeAssembly)
        {
            var group = Assert.Single(firstResult);
            Assert.Equal(batch.Id, group.PartBatchId);
            Assert.Equal(new[] { "Acceptance", "Register", "Finish" }, group.Histories.Select(history => history.Action));
        }
        else
        {
            Assert.Empty(firstResult);
        }
        if (includeAssembly)
            Assert.Equal(batch.Id, Assert.Single(secondResult).PartBatchId);
        else
            Assert.Empty(secondResult);
        Assert.Equal(firstProductAssigned ? 1 : 0, await context.OrderPartStks.CountAsync());
        Assert.Equal(3, await context.PartHistories.CountAsync());
        Assert.False(context.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetStkHistoryAsync_IncludesLotAssemblyOutsideProductRequirements(bool noOrders)
    {
        if (noOrders)
            _orders.Clear();
        var assemblyBatch = CreateBatch(1, 202);
        var otherLotBatch = CreateBatch(2);
        _assys.AddRange(
        [
            new Assy { LotId = 1, PartBatchId = assemblyBatch.Id, PartBatch = assemblyBatch, UserId = 42 },
            new Assy { LotId = 1, PartBatchId = assemblyBatch.Id, PartBatch = assemblyBatch, UserId = 42 },
            new Assy { LotId = 1, PartBatchId = null, UserId = 42 },
            new Assy { LotId = 2, PartBatchId = otherLotBatch.Id, PartBatch = otherLotBatch, UserId = 42 }
        ]);

        var group = Assert.Single(await _service.GetStkHistoryAsync("LOT-1", 10));

        Assert.Equal(assemblyBatch.Id, group.PartBatchId);
        Assert.Equal("PART-202", group.InventoryCode);
        Assert.Equal(new[] { "Acceptance", "Register", "Finish" }, group.Histories.Select(history => history.Action));
        Assert.All(_orders.SelectMany(order => order.OrderParts), part => Assert.Empty(part.OrderPartStks));
        _orderRepository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task GetStkHistoryAsync_WhenNoBatchesAreLinked_ReturnsEmptyList()
    {
        Assert.Empty(await _service.GetStkHistoryAsync("LOT-1", 10));
    }

    [Fact]
    public async Task GetStkHistoryAsync_WhenNoOrderRequirementsExist_ReturnsEmptyList()
    {
        _orders.Clear();

        Assert.Empty(await _service.GetStkHistoryAsync("LOT-1", 10));

    }

    [Fact]
    public async Task GetStkHistoryAsync_WhenLotDoesNotExist_Throws()
    {
        _lots.Clear();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetStkHistoryAsync("LOT-1", 10));

        _productRepository.VerifyNoOtherCalls();
        _orderRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetStkHistoryAsync_WhenProductIsNotLinkedToLot_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetStkHistoryAsync("LOT-1", 20));

        _orderRepository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, 10)]
    [InlineData("", 10)]
    [InlineData("  ", 10)]
    [InlineData("LOT-1", 0)]
    [InlineData("LOT-1", -1)]
    public async Task GetStkHistoryAsync_RejectsInvalidParameters(string? lotNumber, int productId)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetStkHistoryAsync(lotNumber!, productId));

        _lotRepository.VerifyNoOtherCalls();
        _productRepository.VerifyNoOtherCalls();
        _orderRepository.VerifyNoOtherCalls();
    }
}
