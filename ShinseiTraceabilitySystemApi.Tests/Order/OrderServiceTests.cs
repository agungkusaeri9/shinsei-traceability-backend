using System.Linq.Expressions;
using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using DomainEntites = ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Tests.Orders;

public class OrderServiceTests
{
    private static OrderService CreateSut(
        Mock<IOrderRepository> orderRepositoryMock,
        Mock<ILineRepository>? lineRepositoryMock = null,
        Mock<IMachineRepository>? machineRepositoryMock = null,
        Mock<ICustomerRepository>? customerRepositoryMock = null,
        Mock<IProductRepository>? productRepositoryMock = null,
        Mock<IPartRepository>? partRepositoryMock = null,
        Mock<IProductPartRepository>? productPartRepositoryMock = null,
        Mock<IPCBModelRepository>? pcbModelRepositoryMock = null,
        Mock<IPartBatchRepository>? partBatchRepositoryMock = null,
        Mock<IAreaService>? areaServiceMock = null,
        AppDbContext? dbContext = null,
        Mock<ICurrentUserService>? currentUserServiceMock = null,
        Mock<IOrderLotService>? orderLotServiceMock = null,
        Mock<IGenericRepository<OrderPO>>? orderPORepositoryMock = null,
        Mock<IPartHistoryService>? partHistoryServiceMock = null)
    {
        lineRepositoryMock ??= new Mock<ILineRepository>();
        machineRepositoryMock ??= new Mock<IMachineRepository>();
        customerRepositoryMock ??= new Mock<ICustomerRepository>();
        productRepositoryMock ??= new Mock<IProductRepository>();
        partRepositoryMock ??= new Mock<IPartRepository>();
        productPartRepositoryMock ??= new Mock<IProductPartRepository>();
        pcbModelRepositoryMock ??= new Mock<IPCBModelRepository>();
        partBatchRepositoryMock ??= new Mock<IPartBatchRepository>();
        areaServiceMock ??= new Mock<IAreaService>();
        areaServiceMock.Setup(x => x.IsWarehouseAreaAsync(It.IsAny<string?>())).ReturnsAsync(true);
        currentUserServiceMock ??= new Mock<ICurrentUserService>();
        orderLotServiceMock ??= new Mock<IOrderLotService>();
        orderPORepositoryMock ??= new Mock<IGenericRepository<OrderPO>>();

        if (dbContext == null)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            dbContext = new AppDbContext(options);
        }

        var loggerMock = new Mock<ILogger<OrderService>>();

        TypeAdapterConfig.GlobalSettings.Scan(typeof(OrderService).Assembly);

        return new OrderService(
            orderRepositoryMock.Object,
            lineRepositoryMock.Object,
            machineRepositoryMock.Object,
            customerRepositoryMock.Object,
            productRepositoryMock.Object,
            partRepositoryMock.Object,
            productPartRepositoryMock.Object,
            pcbModelRepositoryMock.Object,
            partBatchRepositoryMock.Object,
            areaServiceMock.Object,
            loggerMock.Object,
            dbContext,
            currentUserServiceMock.Object,
            orderLotServiceMock.Object,
            orderPORepositoryMock.Object,
            (partHistoryServiceMock ?? new Mock<IPartHistoryService>()).Object
        );
    }

    private static ProductPart CreateSmtProductPart(int partId, int id = 55, int jetNumber = 12) => new()
    {
        Id = id, ProductId = 10, PartId = partId, Quantity = 1, JetNumber = jetNumber,
        LineId = 3, MachineId = 4,
        Line = new Line { Id = 3, Name = "Line 3" },
        Machine = new Machine { Id = 4, Name = "Machine 4" }
    };

    private static OrderPoLot CreateOrderPoLot(
        string poNumber,
        string lotNumber = "LOT-1",
        int id = 1)
    {
        return new OrderPoLot
        {
            Id = id,
            OrderPOId = id,
            OrderPO = new OrderPO { Id = id, PONumber = poNumber },
            OrderLotId = id,
            OrderLot = new OrderLot { Id = id, LotNumber = lotNumber }
        };
    }

    private static AppDbContext CreateDbContextWithWarehouseHistory(params int[] batchIds)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var dbContext = new AppDbContext(options);

        dbContext.Areas.Add(new DomainEntites.Area { Id = 1, Name = "Warehouse" });

        foreach (var id in batchIds)
        {
            dbContext.PartHistories.Add(new PartHistory
            {
                PartBatchId = id,
                AreaId = 1,
                Action = PartBatchHistoryAction.StockIn,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        dbContext.SaveChanges();
        return dbContext;
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var sut = CreateSut(orderRepositoryMock);

        var filter = new OrderFilter { Page = 1, Limit = 10, Search = "ORD" };
        var entities = new List<Order>
        {
            new()
            {
                Id = 1,
                OrderPoLotId = 1,
                OrderPoLot = CreateOrderPoLot("PO1"),
                OrderNumber = "ORD1",
                Customer = new Customer { Id = 1, Name = "C1" },
                PCBModel = new PCBModel { Id = 1, Name = "PCB1" },
                OrderType = "PART"
            }
        };

        var repoResult = new PaginatedList<Order>(entities, page: 1, limit: 10, totalPages: 1, total: 1);

        orderRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Order, bool>>?>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>?>(),
                It.IsAny<string>()))
            .ReturnsAsync(repoResult);

        var result = await sut.GetAllAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(1, result.Page);
        Assert.Equal(10, result.Limit);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal(1, result.Total);
        Assert.Single(result.Items);
        Assert.Equal("ORD1", result.Items[0].OrderNumber);

        orderRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var sut = CreateSut(orderRepositoryMock);

        var entity = new Order
        {
            Id = 10,
            OrderPoLotId = 1,
            OrderPoLot = CreateOrderPoLot("PO-X"),
            OrderNumber = "ORD-X",
            Customer = new Customer { Id = 1, Name = "Cust" },
            PCBModel = new PCBModel { Id = 1, Name = "PCB" },
            OrderType = "PART"
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), "Customer,OrderLotProduct.Product,OrderItems,OrderItems.PartBatch,OrderItems.PartBatch.Part,OrderItems.PartBatch.Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,OrderItems.PartBatch.Maker,OrderItems.PartBatch.Supplier,OrderItems.Line,OrderItems.Machine,MaterialFeedings,OrderPoLot.OrderLot,OrderPoLot.OrderPO,OrderParts,OrderParts.Part"))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("ORD-X", result.OrderNumber);

        orderRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByOrderNumberAsync_WhenFound_ReturnsMappedDto()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var sut = CreateSut(orderRepositoryMock);

        var entity = new Order
        {
            Id = 20,
            OrderPoLotId = 1,
            OrderPoLot = CreateOrderPoLot("PO-Y"),
            OrderNumber = "ORD-Y",
            Customer = new Customer { Id = 1, Name = "Cust" },
            PCBModel = new PCBModel { Id = 1, Name = "PCB" },
            OrderType = "PART"
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), "Customer,OrderLotProduct.Product,OrderItems,OrderItems.PartBatch,OrderItems.PartBatch.Part,OrderItems.PartBatch.Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,OrderItems.PartBatch.Maker,OrderItems.PartBatch.Supplier,OrderItems.Line,OrderItems.Machine,MaterialFeedings,OrderPoLot.OrderLot,OrderPoLot.OrderPO,OrderParts,OrderParts.Part"))
            .ReturnsAsync(entity);

        var result = await sut.GetByOrderNumberAsync("ORD-Y");

        Assert.NotNull(result);
        Assert.Equal(20, result.Id);
        Assert.Equal("ORD-Y", result.OrderNumber);

        orderRepositoryMock.VerifyAll();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetByLotNumbersAsync_ReturnsDistinctFedStksPerOrder(bool reverseOrder)
    {
        var part = new Part { Id = 11, Name = "PART-11" };
        var sharedBatch = new PartBatch
        {
            Id = 101, StkNumber = "STK-101", PartId = part.Id, Part = part
        };
        var secondBatch = new PartBatch
        {
            Id = 102, StkNumber = "STK-102", PartId = part.Id, Part = part
        };
        var firstOrder = CreateAvailabilityOrder(1, part, 0);
        var secondOrder = CreateAvailabilityOrder(2, part, 0);
        firstOrder.OrderPoLot = CreateOrderPoLot("PO-1", "LOT-1");
        firstOrder.OrderItems.Add(new OrderItem { PartBatchId = 103 });
        firstOrder.MaterialFeedings =
        [
            new MaterialFeeding
            {
                Id = 1, OrderId = 1,
                MaterialFeedingItems =
                [new MaterialFeedingItem { Id = 1, PartBatchId = sharedBatch.Id, PartBatch = sharedBatch }]
            },
            new MaterialFeeding
            {
                Id = 2, OrderId = 1,
                MaterialFeedingItems =
                [new MaterialFeedingItem { Id = 2, PartBatchId = sharedBatch.Id, PartBatch = sharedBatch }]
            }
        ];
        secondOrder.MaterialFeedings =
        [
            new MaterialFeeding
            {
                Id = 3, OrderId = 2,
                MaterialFeedingItems =
                [
                    new MaterialFeedingItem { Id = 3, PartBatchId = sharedBatch.Id, PartBatch = sharedBatch },
                    new MaterialFeedingItem { Id = 4, PartBatchId = secondBatch.Id, PartBatch = secondBatch }
                ]
            }
        ];
        var sut = CreateAvailabilitySut([firstOrder, secondOrder]);
        var requestedLotNumbers = reverseOrder
            ? new[] { "LOT-2", "LOT-1" }
            : new[] { "LOT-1", "LOT-2" };
        var expectedOrderNumbers = reverseOrder
            ? new[] { "ORD-2", "ORD-1" }
            : new[] { "ORD-1", "ORD-2" };

        var result = await sut.GetByLotNumbersAsync(requestedLotNumbers);

        Assert.Equal(expectedOrderNumbers, result.Orders.Select(order => order.OrderNumber));
        var firstSummary = Assert.Single(result.Orders, order => order.Id == firstOrder.Id);
        var secondSummary = Assert.Single(result.Orders, order => order.Id == secondOrder.Id);
        Assert.Equal("PO-1", firstSummary.PoNumber);
        Assert.Equal("LOT-1", firstSummary.LotNumber);
        Assert.Equal(101, Assert.Single(firstSummary.FinishParts).PartId);
        Assert.Equal(new[] { 101, 102 }, secondSummary.FinishParts.Select(item => item.PartId).OrderBy(id => id));
        Assert.Equal(new[] { "STK-101", "STK-102" }, secondSummary.FinishParts.OrderBy(item => item.PartId).Select(item => item.StkNumber));
        Assert.All(result.Orders.SelectMany(order => order.FinishParts), item =>
        {
            Assert.Equal(part.Name, item.PartNumber);
            Assert.Equal(1, item.StkCount);
        });
        Assert.Empty(result.AvailableParts);
        Assert.Empty(result.MissingParts);
    }

    private static Order CreateAvailabilityOrder(int id, Part part, int deficit)
    {
        return new Order
        {
            Id = id, OrderNumber = $"ORD-{id}", OrderType = "PART",
            OrderPoLotId = id,
            OrderPoLot = CreateOrderPoLot($"PO-{id}", $"LOT-{id}", id),
            OrderParts =
            [
                new OrderParts
                {
                    PartId = part.Id, Part = part,
                    PartCount = Math.Max(deficit, 1000), Deficit = deficit
                }
            ]
        };
    }

    private static OrderService CreateAvailabilitySut(
        IReadOnlyList<Order> orders,
        IReadOnlyList<PartBatch>? batches = null,
        IReadOnlySet<string>? warehouseStks = null)
    {
        var orderRepository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var batchRepository = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var historyService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        orderRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                "Customer,OrderLotProduct.Product,OrderPoLot.OrderLot,OrderPoLot.OrderPO,OrderItems,UpdatedByUser,OrderParts.Part,MaterialFeedings.MaterialFeedingItems.PartBatch.Part", false))
            .ReturnsAsync((Expression<Func<Order, bool>> predicate,
                Func<IQueryable<Order>, IOrderedQueryable<Order>> orderBy, string includes, bool tracking) =>
                orders.Where(predicate.Compile()).ToList());
        orderRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<Order, bool>> predicate, string includes) =>
                orders.FirstOrDefault(predicate.Compile()));
        batchRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(), "", false))
            .ReturnsAsync((Expression<Func<PartBatch, bool>> predicate,
                Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>> orderBy, string includes, bool tracking) =>
            {
                var query = (batches ?? []).AsQueryable().Where(predicate);
                return (orderBy == null ? query : orderBy(query)).ToList();
            });
        historyService.Setup(service => service.IsWarehouseStockInAsync(It.IsAny<string>()))
            .ReturnsAsync((string stk) => warehouseStks?.Contains(stk) ?? true);
        return CreateSut(orderRepository, partBatchRepositoryMock: batchRepository,
            partHistoryServiceMock: historyService);
    }

    [Theory]
    [InlineData(400, 400, 1, 1000)]
    [InlineData(600, 600, 2, 1000)]
    [InlineData(1000, 1, 2, 1000)]
    [InlineData(800, 800, 4, 400)]
    public async Task GetByLotNumbersAsync_CombinesDeficitsBeforeRoundingAndSelectsFifo(
        int firstDeficit, int secondDeficit, int expectedStks, int baseQuantity)
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = baseQuantity };
        var orders = new[]
        {
            CreateAvailabilityOrder(1, part, firstDeficit),
            CreateAvailabilityOrder(2, part, secondDeficit)
        };
        var batches = new[] { 4, 3, 1, 2 }.Select(number => new PartBatch
        {
            Id = 100 + number, PartId = part.Id, StkNumber = $"STK-{number}",
            Quantity = baseQuantity,
            Status = "AVAILABLE", ReceivedDate = new DateTime(2026, 1, number)
        }).ToList();
        var sut = CreateAvailabilitySut(orders, batches);

        var result = await sut.GetByLotNumbersAsync(["LOT-2", "LOT-1"]);

        Assert.Equal(new[] { "ORD-2", "ORD-1" }, result.Orders.Select(order => order.OrderNumber));
        Assert.Equal(Enumerable.Range(1, expectedStks).Select(number => $"STK-{number}"),
            result.AvailableParts.Select(stock => stock.StkNumber));
        Assert.Equal(Enumerable.Range(1, expectedStks).Select(number => 100 + number),
            result.AvailableParts.Select(stock => stock.PartId));
        Assert.All(result.AvailableParts, stock => Assert.Equal(1, stock.StkCount));
        Assert.Empty(result.MissingParts);
        Assert.All(result.Orders, order => Assert.Empty(order.FinishParts));
        Assert.Equal(new[] { firstDeficit, secondDeficit }, orders.SelectMany(order => order.OrderParts).Select(row => row.Deficit));
        Assert.All(orders.SelectMany(order => order.OrderParts), row => Assert.Empty(row.OrderPartStks));
        Assert.All(batches, batch => Assert.Equal("AVAILABLE", batch.Status));
    }

    [Fact]
    public async Task GetByLotNumbersAsync_FiltersStockAndReportsCombinedShortagesPerPart()
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1000 };
        var secondPart = new Part { Id = 6, Name = "Part 6", Qty = 500 };
        var firstOrder = CreateAvailabilityOrder(1, part, 1800);
        var secondOrder = CreateAvailabilityOrder(2, part, 700);
        secondOrder.OrderParts.Add(new OrderParts { PartId = secondPart.Id, Part = secondPart, Deficit = 1000 });
        var batches = Enumerable.Range(1, 5).Select(number => new PartBatch
        {
            Id = 100 + number, PartId = number == 4 ? 99 : part.Id,
            StkNumber = $"STK-{number}", Status = number == 3 ? "USED" : "AVAILABLE",
            ReceivedDate = new DateTime(2026, 1, number)
        }).ToList();
        var sut = CreateAvailabilitySut([firstOrder, secondOrder], batches,
            new HashSet<string> { "STK-1", "STK-3", "STK-4", "STK-5" });

        var result = await sut.GetByLotNumbersAsync(["LOT-1", "LOT-2"]);

        Assert.Equal(new[] { "STK-1", "STK-5" }, result.AvailableParts.Select(stock => stock.StkNumber));
        Assert.Collection(result.MissingParts,
            missing =>
            {
                Assert.Equal(part.Id, missing.PartId);
                Assert.Equal("Part 5", missing.PartNumber);
                Assert.Equal(1, missing.StkCount);
            },
            missing =>
            {
                Assert.Equal(secondPart.Id, missing.PartId);
                Assert.Equal(2, missing.StkCount);
            });
    }

    [Fact]
    public async Task GetByLotNumbersAsync_TrimsAndDeduplicatesRequestedLots()
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1000 };
        var sut = CreateAvailabilitySut([CreateAvailabilityOrder(1, part, 400)]);

        var result = await sut.GetByLotNumbersAsync([" LOT-1 ", "LOT-1", "lot-1"]);

        Assert.Equal("ORD-1", Assert.Single(result.Orders).OrderNumber);
        Assert.Equal(1, Assert.Single(result.MissingParts).StkCount);
    }

    [Fact]
    public async Task GetByLotNumbersAsync_IncludesAllLotOrdersAcrossProductsAndPosInIdOrder()
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1000 };
        var first = CreateAvailabilityOrder(3, part, 200);
        first.OrderPoLot = CreateOrderPoLot("PO-A", "LOT-A", 7);
        first.OrderLotProduct = new OrderLotProduct { ProductId = 10 };
        var second = CreateAvailabilityOrder(1, part, 200);
        second.OrderPoLot = CreateOrderPoLot("PO-B", "LOT-A", 8);
        second.OrderPoLot.OrderLotId = first.OrderPoLot.OrderLotId;
        second.OrderPoLot.OrderLot = first.OrderPoLot.OrderLot;
        second.OrderLotProduct = new OrderLotProduct { ProductId = 20 };
        second.Status = OrderStatus.Partial;
        var delivered = CreateAvailabilityOrder(2, part, 0);
        delivered.OrderPoLot = first.OrderPoLot;
        delivered.Status = OrderStatus.OrderDelivered;
        var otherLot = CreateAvailabilityOrder(4, part, 10000);
        var unlinked = CreateAvailabilityOrder(5, part, 10000);
        unlinked.OrderPoLot = null!;
        var sut = CreateAvailabilitySut([first, otherLot, delivered, unlinked, second]);

        var result = await sut.GetByLotNumbersAsync(["LOT-A"]);

        Assert.Equal(new[] { 1, 2, 3 }, result.Orders.Select(order => order.Id));
        Assert.Equal(new[] { "PO-B", "PO-A", "PO-A" }, result.Orders.Select(order => order.PoNumber));
        Assert.All(result.Orders, order => Assert.Equal("LOT-A", order.LotNumber));
        Assert.Equal(1, Assert.Single(result.MissingParts).StkCount);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("empty")]
    [InlineData("empty-value")]
    [InlineData("whitespace")]
    [InlineData("null-entry")]
    [InlineData("mixed")]
    public async Task GetByLotNumbersAsync_RejectsInvalidInputBeforeQuerying(string invalidCase)
    {
        string[]? numbers = invalidCase switch
        {
            "null" => null,
            "empty" => [],
            "empty-value" => [""],
            "whitespace" => ["  "],
            "null-entry" => [null!],
            _ => ["LOT-1", " "]
        };
        var repository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var sut = CreateSut(repository);

        await Assert.ThrowsAsync<ArgumentException>(() => sut.GetByLotNumbersAsync(numbers!));

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetByLotNumbersAsync_ReportsLotsWithoutOrdersWithoutReturningPartialRequirements(bool anyFound)
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1000 };
        var sut = CreateAvailabilitySut(anyFound ? [CreateAvailabilityOrder(1, part, 400)] : []);

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            sut.GetByLotNumbersAsync(["LOT-1", "MISSING-A", "MISSING-B"]));

        Assert.Contains("MISSING-A", exception.Message);
        Assert.Contains("MISSING-B", exception.Message);
        if (!anyFound)
            Assert.Contains("LOT-1", exception.Message);
    }

    [Fact]
    public async Task GetByLotNumbersAsync_RejectsAmbiguousStoredOrderNumbers()
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1000 };
        var first = CreateAvailabilityOrder(1, part, 400);
        var second = CreateAvailabilityOrder(2, part, 400);
        second.OrderNumber = first.OrderNumber;
        var sut = CreateAvailabilitySut([first, second]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetByLotNumbersAsync(["LOT-1", "LOT-2"]));
    }

    [Fact]
    public async Task GetByLotNumbersAsync_ExcludesNonPositiveDeficitsBeforeSumming()
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1000 };
        var sut = CreateAvailabilitySut([
            CreateAvailabilityOrder(1, part, 400),
            CreateAvailabilityOrder(2, part, 0),
            CreateAvailabilityOrder(3, part, -1000)
        ]);

        var result = await sut.GetByLotNumbersAsync(["LOT-1", "LOT-2", "LOT-3"]);

        Assert.Equal(3, result.Orders.Count);
        Assert.Equal(1, Assert.Single(result.MissingParts).StkCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetByLotNumbersAsync_WhenNoPositiveRequirements_ReturnsEmptyStockLists(bool noParts)
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1000 };
        var orders = new[] { CreateAvailabilityOrder(1, part, 0), CreateAvailabilityOrder(2, part, -1) };
        if (noParts)
            foreach (var order in orders)
                order.OrderParts.Clear();
        var sut = CreateAvailabilitySut(orders);

        var result = await sut.GetByLotNumbersAsync(["LOT-1", "LOT-2"]);

        Assert.Equal(2, result.Orders.Count);
        Assert.Empty(result.AvailableParts);
        Assert.Empty(result.MissingParts);
    }

    [Fact]
    public async Task GetByLotNumbersAsync_SumsDeficitsBeyondIntMaxValueWithoutOverflow()
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = int.MaxValue };
        var sut = CreateAvailabilitySut([
            CreateAvailabilityOrder(1, part, int.MaxValue),
            CreateAvailabilityOrder(2, part, int.MaxValue)
        ]);

        var result = await sut.GetByLotNumbersAsync(["LOT-1", "LOT-2"]);

        Assert.Equal(2, Assert.Single(result.MissingParts).StkCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetByLotNumbersAsync_WhenPackQuantityIsInvalid_ReportsPartAsMissing(int? quantity)
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = quantity };
        var sut = CreateAvailabilitySut([
            CreateAvailabilityOrder(1, part, 400), CreateAvailabilityOrder(2, part, 400)
        ]);

        var result = await sut.GetByLotNumbersAsync(["LOT-1", "LOT-2"]);

        var missing = Assert.Single(result.MissingParts);
        Assert.Equal(part.Id, missing.PartId);
        Assert.Equal(1, missing.StkCount);
        Assert.Empty(result.AvailableParts);
    }

    [Fact]
    public async Task GetByLotNumbersAsync_WhenStkCountExceedsDtoLimit_Throws()
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1 };
        var sut = CreateAvailabilitySut([
            CreateAvailabilityOrder(1, part, int.MaxValue),
            CreateAvailabilityOrder(2, part, int.MaxValue)
        ]);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.GetByLotNumbersAsync(["LOT-1", "LOT-2"]));

        Assert.Contains("supported limit", exception.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExistingOrderLookup_AggregatesRepeatedRequirementsWithoutDuplicateStock(bool byNumber)
    {
        var part = new Part { Id = 5, Name = "Part 5", Qty = 1000 };
        var order = CreateAvailabilityOrder(1, part, 400);
        order.OrderParts.Add(new OrderParts { PartId = part.Id, Part = part, Deficit = 400, MachineId = 7 });
        var sut = CreateAvailabilitySut([order]);

        var result = byNumber
            ? await sut.GetByOrderNumberAsync("ORD-1")
            : await sut.GetByIdAsync(1);

        Assert.Equal(order.Id, result.Id);
        Assert.Equal(order.OrderNumber, result.OrderNumber);
        Assert.Equal(1, Assert.Single(result.MissingParts).StkCount);
    }

    [Fact]
    public async Task CreateByPartAsync_WhenValid_CreatesOrderAndReturnsDto()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var dbContext = CreateDbContextWithWarehouseHistory(100);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            null,
            null,
            null,
            pcbModelRepositoryMock,
            partBatchRepositoryMock,
            dbContext: dbContext,
            orderPORepositoryMock: orderPORepositoryMock);

        var dto = new OrderCreateByPartDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-1",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            OrderItems = new List<OrderItemCreateDto>
            {
                new() { PartBatchId = 100, LineId = 1, MachineId = 1 }
            }
        };

        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber)).ReturnsAsync(false);
        orderPORepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderPO { Id = 1, PONumber = "PO-1" });

        var partBatch = new PartBatch
        {
            Id = 100,
            Status = "AVAILABLE",
            ExpiredDate = DateTime.UtcNow.AddDays(1)
        };

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 100 }))))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        Order? savedOrder = null;

        orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) =>
            {
                o.Id = 1;
                savedOrder = o;
                return o;
            });

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(() => savedOrder!);

        var result = await sut.CreateByPartAsync(dto);

        Assert.NotNull(result);
        Assert.Equal("ORD-1", result.OrderNumber);
        Assert.Equal("PART", result.OrderType);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        pcbModelRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateByPartAsync_WhenValid_UpdatesOrderAndReturnsDto()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var dbContext = CreateDbContextWithWarehouseHistory(200);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            null,
            null,
            null,
            pcbModelRepositoryMock,
            partBatchRepositoryMock,
            dbContext: dbContext,
            orderPORepositoryMock: orderPORepositoryMock);

        var dto = new OrderUpdateByPartDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-UPDATED",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            OrderItems = new List<OrderItemCreateDto>
            {
                new() { PartBatchId = 200, LineId = 1, MachineId = 1 }
            }
        };

        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber && x.Id != 10)).ReturnsAsync(false);
        orderPORepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderPO { Id = 1, PONumber = "PO-1" });

        var existingOrder = new Order
        {
            Id = 10,
            OrderPoLotId = 1,
            OrderPoLot = CreateOrderPoLot("PO-OLD"),
            OrderNumber = "ORD-OLD",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderType = "PART",
            OrderItems = new List<OrderItem>(),
            MaterialFeedings = new List<MaterialFeeding>()
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existingOrder);

        var partBatch = new PartBatch
        {
            Id = 200,
            Status = "AVAILABLE",
            ExpiredDate = DateTime.UtcNow.AddDays(1)
        };

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 200 }))))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        orderRepositoryMock
            .Setup(r => r.UpdateAsync(existingOrder))
            .ReturnsAsync((Order o) => o);

        var result = await sut.UpdateByPartAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("ORD-UPDATED", result.OrderNumber);
        Assert.Equal("PART", result.OrderType);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        pcbModelRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(int.MaxValue, false)]
    public async Task CreateByProductAsync_SumsPositionQuantitiesBeforeStockValidation(int additionalQuantity, bool enoughStock)
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var productPartRepositoryMock = new Mock<IProductPartRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var dbContext = CreateDbContextWithWarehouseHistory(1000);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            productRepositoryMock,
            null,
            productPartRepositoryMock,
            pcbModelRepositoryMock,
            partBatchRepositoryMock,
            dbContext: dbContext,
            orderPORepositoryMock: orderPORepositoryMock);

        var dto = new OrderCreateByProductDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-M-1",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            ProductId = 99,
            LotQuantity = 2,
            OrderItems = new List<OrderItemCreateByStkDto>
            {
                new() { StkNumber = "STK1", LineId = 1, MachineId = 1 }
            }
        };

        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber)).ReturnsAsync(false);
        orderPORepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderPO { Id = 1, PONumber = "PO-1" });

        productRepositoryMock
            .Setup(r => r.GetByAsync(x => x.Id == dto.ProductId, It.IsAny<string>()))
            .ReturnsAsync(new Product { Id = 99, Name = "Product-X" });

        var productParts = new List<ProductPart>
        {
            new() { Id = 1, ProductId = 99, PartId = 1, Quantity = 1 }
        };
        if (additionalQuantity > 0)
            productParts.Add(new ProductPart { Id = 2, ProductId = 99, PartId = 1, Quantity = additionalQuantity, JetNumber = 1 });

        productPartRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ProductPart, bool>>>(),
                It.IsAny<Func<IQueryable<ProductPart>, IOrderedQueryable<ProductPart>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(productParts);

        var candidateBatches = new List<PartBatch>
        {
            new()
            {
                Id = 1000,
                PartId = 1,
                Quantity = 5,
                Status = "AVAILABLE",
                ExpiredDate = DateTime.UtcNow.AddDays(1),
                StkNumber = "STK1"
            }
        };

        partBatchRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(candidateBatches);

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(candidateBatches);

        Order? savedProductOrder = null;

        orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) =>
            {
                o.Id = 50;
                savedProductOrder = o;
                return o;
            });

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(() => savedProductOrder!);

        if (!enoughStock)
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateByProductAsync(dto));
            Assert.Contains("Not enough quantity", exception.Message);
            orderRepositoryMock.Verify(repo => repo.AddAsync(It.IsAny<Order>()), Times.Never);
            return;
        }
        var result = await sut.CreateByProductAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(50, result.Id);
        Assert.Equal("PRODUCT", result.OrderType);
        Assert.Single(result.OrderItems);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        productRepositoryMock.VerifyAll();
        productPartRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(3, true)]
    [InlineData(5, false)]
    [InlineData(int.MaxValue, false)]
    public async Task UpdateByProductAsync_SumsPositionQuantitiesBeforeStockValidation(int additionalQuantity, bool enoughStock)
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var productPartRepositoryMock = new Mock<IProductPartRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var dbContext = CreateDbContextWithWarehouseHistory(1000, 1001);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            productRepositoryMock,
            null,
            productPartRepositoryMock,
            pcbModelRepositoryMock,
            partBatchRepositoryMock,
            dbContext: dbContext,
            orderPORepositoryMock: orderPORepositoryMock);

        var dto = new OrderUpdateByProductDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-M-UPDATED",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            ProductId = 99,
            LotQuantity = 2,
            OrderItems = new List<OrderItemCreateByStkDto>
            {
                new() { StkNumber = "STK1", LineId = 1, MachineId = 1 }
            }
        };

        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber && x.Id != 10)).ReturnsAsync(false);
        orderPORepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderPO { Id = 1, PONumber = "PO-1" });

        productRepositoryMock
            .Setup(r => r.GetByAsync(x => x.Id == dto.ProductId, It.IsAny<string>()))
            .ReturnsAsync(new Product { Id = 99, Name = "Product-X" });

        var existingOrder = new Order
        {
            Id = 10,
            OrderPoLotId = 1,
            OrderPoLot = CreateOrderPoLot("PO-OLD"),
            OrderNumber = "ORD-OLD",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderLotProductId = 1,
            OrderLotProduct = new OrderLotProduct { Id = 1, ProductId = 99 },
            OrderType = "PRODUCT",
            OrderItems = new List<OrderItem>
            {
                new() { PartBatchId = 1000 }
            },
            MaterialFeedings = new List<MaterialFeeding>()
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existingOrder);

        var productParts = new List<ProductPart>
        {
            new() { Id = 1, ProductId = 99, PartId = 1, Quantity = 1 }
        };
        if (additionalQuantity > 0)
            productParts.Add(new ProductPart { Id = 2, ProductId = 99, PartId = 1, Quantity = additionalQuantity, JetNumber = 1 });

        productPartRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ProductPart, bool>>>(),
                It.IsAny<Func<IQueryable<ProductPart>, IOrderedQueryable<ProductPart>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(productParts);

        var candidateBatches = new List<PartBatch>
        {
            new()
            {
                Id = 1000,
                PartId = 1,
                Quantity = 5,
                Status = "AVAILABLE",
                ExpiredDate = DateTime.UtcNow.AddDays(1),
                StkNumber = "STK1"
            },
            new()
            {
                Id = 1001,
                PartId = 1,
                Quantity = 5,
                Status = "AVAILABLE",
                ExpiredDate = DateTime.UtcNow.AddDays(1),
                StkNumber = "STK2"
            }
        };

        partBatchRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(candidateBatches);

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(candidateBatches);

        orderRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) => o);

        if (!enoughStock)
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateByProductAsync(10, dto));
            Assert.Contains("Not enough quantity", exception.Message);
            orderRepositoryMock.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
            return;
        }
        var result = await sut.UpdateByProductAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("ORD-M-UPDATED", result.OrderNumber);
        Assert.Equal("PRODUCT", result.OrderType);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        productRepositoryMock.VerifyAll();
        productPartRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateByPartRequirementAsync_UsesLotQuantityAsRequirement()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var orderLotServiceMock = new Mock<IOrderLotService>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var part = new Part { Id = 5, Code = "PART-5", Name = "Part 5", Qty = 50 };
        var orderPO = new OrderPO { Id = 10, PONumber = "PO-1" };
        var orderLot = new OrderLot { Id = 20, LotNumber = "LOT-1" };
        var lotProduct = new OrderLotProduct
        {
            Id = 30, OrderLotId = orderLot.Id, ProductId = 2, Quantity = 100,
            Product = new Product { Id = 2, Name = "Product 2", Code = "PRODUCT-2" }
        };
        Order? savedOrder = null;

        orderRepositoryMock
            .Setup(repository => repository.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>() ))
            .ReturnsAsync(false);
        customerRepositoryMock
            .Setup(repository => repository.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>() ))
            .ReturnsAsync(true);
        productRepositoryMock
            .Setup(repository => repository.ExistsAsync(It.IsAny<Expression<Func<Product, bool>>>() ))
            .ReturnsAsync(true);
        partRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Part, bool>>>(),
                It.IsAny<Func<IQueryable<Part>, IOrderedQueryable<Part>>>(),
                It.IsAny<string>(),
                false))
            .ReturnsAsync([part]);
        orderLotServiceMock
            .Setup(service => service.ResolveOrderLotIdAsync("LOT-1"))
            .ReturnsAsync(orderLot.Id);
        orderLotServiceMock
            .Setup(service => service.ResolveOrderLotProductIdAsync(orderLot.Id, 2, 100))
            .ReturnsAsync(lotProduct.Id);
        orderPORepositoryMock
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<OrderPO, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(orderPO);
        orderRepositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order order) =>
            {
                order.Id = 1;
                order.OrderPoLot = new OrderPoLot
                {
                    Id = order.OrderPoLotId,
                    OrderPOId = orderPO.Id,
                    OrderPO = orderPO,
                    OrderLotId = orderLot.Id,
                    OrderLot = orderLot
                };
                order.OrderLotProduct = lotProduct;
                foreach (var orderPart in order.OrderParts)
                    orderPart.Part = part;
                savedOrder = order;
                return order;
            });
        orderRepositoryMock
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(() => savedOrder);
        partBatchRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                false))
            .ReturnsAsync([]);

        var sut = CreateSut(
            orderRepositoryMock,
            customerRepositoryMock: customerRepositoryMock,
            productRepositoryMock: productRepositoryMock,
            partRepositoryMock: partRepositoryMock,
            partBatchRepositoryMock: partBatchRepositoryMock,
            orderLotServiceMock: orderLotServiceMock,
            orderPORepositoryMock: orderPORepositoryMock);

        var result = await sut.CreateByPartRequirementAsync(new OrderCreateByPartRequirementDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            ProductId = 2,
            PCBModelFace = 'A',
            OrderNumber = "ORD-1",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow,
            LotQuantity = 100,
            Parts =
            [
                new OrderPartRequirementCreateDto { PartId = part.Id }
            ]
        });

        Assert.Equal(lotProduct.Id, savedOrder!.OrderLotProductId);
        var requirement = Assert.Single(savedOrder.OrderParts);
        Assert.Equal(100, requirement.PartCount);
        Assert.Equal(100, requirement.Deficit);
        Assert.Equal(100, result.LotQuantity);
        Assert.Equal(2, Assert.Single(result.MissingParts).StkCount);
        orderLotServiceMock.Verify(service => service.ResolveOrderLotIdAsync("LOT-1"), Times.Once);
        orderLotServiceMock.Verify(service => service.ResolveOrderLotProductIdAsync(orderLot.Id, 2, 100), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateByProductWithPartsAsync_UsesFinalQuantityAndCopiesOnlyUniqueRouting(bool multiplePositions)
    {
        var orderRepository = new Mock<IOrderRepository>();
        var customerRepository = new Mock<ICustomerRepository>();
        var productRepository = new Mock<IProductRepository>();
        var productPartRepository = new Mock<IProductPartRepository>();
        var partBatchRepository = new Mock<IPartBatchRepository>();
        var orderLotService = new Mock<IOrderLotService>();
        var orderPORepository = new Mock<IGenericRepository<OrderPO>>();
        var part = new Part { Id = 5, Code = "PART-5", Name = "Part 5", Qty = 50 };
        var product = new Product { Id = 2, Name = "Product", Code = "PRODUCT-2", CustomerId = 1 };
        var reference = CreateOrderPoLot("PO-1");
        var lotProduct = new OrderLotProduct
        {
            Id = 1, OrderLotId = reference.OrderLotId, ProductId = product.Id,
            Product = product, Quantity = 100
        };
        Order? savedOrder = null;

        customerRepository.Setup(repo => repo.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>()))
            .ReturnsAsync(true);
        productRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<Product, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(product);
        productPartRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<ProductPart, bool>>>(),
                It.IsAny<Func<IQueryable<ProductPart>, IOrderedQueryable<ProductPart>>>(),
                It.IsAny<string>(), false))
            .ReturnsAsync([
                new ProductPart { PartId = 5, Quantity = 2, LineId = 3, MachineId = 4 },
                new ProductPart { PartId = multiplePositions ? 5 : 6, Quantity = 10, LineId = 7, MachineId = 8 }
            ]);
        orderLotService.Setup(service => service.ResolveOrderLotIdAsync("LOT-1"))
            .ReturnsAsync(reference.OrderLotId);
        orderLotService.Setup(service => service.ResolveOrderLotProductIdAsync(reference.OrderLotId, product.Id, 100))
            .ReturnsAsync(lotProduct.Id);
        orderPORepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(reference.OrderPO);
        orderRepository.Setup(repo => repo.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order order) =>
            {
                order.Id = 1;
                order.OrderPoLot = reference;
                order.OrderLotProduct = lotProduct;
                foreach (var requirement in order.OrderParts)
                    requirement.Part = part;
                savedOrder = order;
                return order;
            });
        orderRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(() => savedOrder);
        partBatchRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(), false))
            .ReturnsAsync([]);

        var sut = CreateSut(orderRepository,
            customerRepositoryMock: customerRepository,
            productRepositoryMock: productRepository,
            productPartRepositoryMock: productPartRepository,
            partBatchRepositoryMock: partBatchRepository,
            orderLotServiceMock: orderLotService,
            orderPORepositoryMock: orderPORepository);

        var result = await sut.CreateByProductWithPartsAsync(new OrderCreateByProductWithPartsDto
        {
            PONumber = "PO-1",
            LotNumber = "LOT-1",
            CustomerId = 1,
            ProductId = 2,
            PCBModelFace = 'A',
            OrderNumber = "ORD-1",
            Date = DateTime.UtcNow,
            LotQuantity = 100,
            Parts = [new OrderProductPartRequirementCreateDto { PartId = 5, Quantity = 250 }]
        });

        Assert.Equal(lotProduct.Id, savedOrder!.OrderLotProductId);
        var requirement = Assert.Single(savedOrder.OrderParts);
        Assert.Equal(5, requirement.PartId);
        Assert.Equal(250, requirement.PartCount);
        Assert.Equal(250, requirement.Deficit);
        Assert.Equal(multiplePositions ? (int?)null : 3, requirement.LineId);
        Assert.Equal(multiplePositions ? (int?)null : 4, requirement.MachineId);
        Assert.Equal(100, result.LotQuantity);
        Assert.Equal(5, Assert.Single(result.MissingParts).StkCount);
        Assert.Empty(savedOrder.OrderItems);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("empty")]
    [InlineData("null-item")]
    [InlineData("invalid-id")]
    [InlineData("zero")]
    [InlineData("negative")]
    [InlineData("duplicate")]
    public async Task CreateByProductWithPartsAsync_RejectsInvalidRequirements(string invalidCase)
    {
        var orderRepository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var parts = invalidCase switch
        {
            "null" => null!,
            "empty" => new List<OrderProductPartRequirementCreateDto>(),
            "null-item" => new List<OrderProductPartRequirementCreateDto> { null! },
            "invalid-id" => [new OrderProductPartRequirementCreateDto { PartId = 0, Quantity = 1 }],
            "zero" => [new OrderProductPartRequirementCreateDto { PartId = 5, Quantity = 0 }],
            "negative" => [new OrderProductPartRequirementCreateDto { PartId = 5, Quantity = -1 }],
            _ => new List<OrderProductPartRequirementCreateDto>
            {
                new() { PartId = 5, Quantity = 100 },
                new() { PartId = 5, Quantity = 200 }
            }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => CreateSut(orderRepository)
            .CreateByProductWithPartsAsync(new OrderCreateByProductWithPartsDto { Parts = parts }));

        orderRepository.Verify(repo => repo.AddAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CreateByProductWithPartsAsync_RejectsPartOutsideProductBom()
    {
        var orderRepository = new Mock<IOrderRepository>();
        var customerRepository = new Mock<ICustomerRepository>();
        var productRepository = new Mock<IProductRepository>();
        var productPartRepository = new Mock<IProductPartRepository>();
        customerRepository.Setup(repo => repo.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>()))
            .ReturnsAsync(true);
        productRepository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<Product, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new Product { Id = 2, Name = "Product", Code = "PRODUCT-2" });
        productPartRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<ProductPart, bool>>>(),
                It.IsAny<Func<IQueryable<ProductPart>, IOrderedQueryable<ProductPart>>>(),
                It.IsAny<string>(), false))
            .ReturnsAsync([new ProductPart { PartId = 5, Quantity = 2 }]);
        var sut = CreateSut(orderRepository,
            customerRepositoryMock: customerRepository,
            productRepositoryMock: productRepository,
            productPartRepositoryMock: productPartRepository);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.CreateByProductWithPartsAsync(new OrderCreateByProductWithPartsDto
            {
                ProductId = 2,
                LotQuantity = 100,
                Parts = [new OrderProductPartRequirementCreateDto { PartId = 999, Quantity = 250 }]
            }));

        Assert.Contains("999", exception.Message);
        orderRepository.Verify(repo => repo.AddAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task GetByLotNumber_UsesConfiguredPositionsInsteadOfLegacyOrderRouting()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var orderLotServiceMock = new Mock<IOrderLotService>(MockBehavior.Strict);
        var lot = new OrderLot { Id = 1, LotNumber = "LOT-1" };
        var part = new Part { Id = 1, Code = "PART-1", Name = "Part 1" };
        var product = new Product
        {
            Id = 10,
            Name = "Product 1",
            Code = "PRODUCT-1",
            ProductParts =
            [
                new ProductPart
                {
                    Id = 1,
                    ProductId = 10,
                    PartId = part.Id,
                    Quantity = 1,
                    JetNumber = 12,
                    LineId = 3, Line = new Line { Id = 3, Name = "Line 3" },
                    MachineId = 4, Machine = new Machine { Id = 4, Name = "Machine 4" }
                }
            ]
        };
        var acceptedBatch = new PartBatch
        {
            Id = 1,
            StkNumber = "STK-ACCEPTED",
            PartId = part.Id,
            Part = part,
            PartHistories =
            [
                new PartHistory { Id = 1, AreaId = 2, Action = PartBatchHistoryAction.StockOut },
                new PartHistory { Id = 2, AreaId = 3, Action = PartBatchHistoryAction.Acceptance }
            ]
        };
        var movedBatch = new PartBatch
        {
            Id = 2,
            StkNumber = "STK-MOVED",
            PartId = part.Id,
            Part = part,
            PartHistories =
            [
                new PartHistory { Id = 3, AreaId = 3, Action = PartBatchHistoryAction.Acceptance },
                new PartHistory { Id = 4, AreaId = 3, Action = PartBatchHistoryAction.Register }
            ]
        };
        var partiallyRoutedBatch = new PartBatch
        {
            Id = 3,
            StkNumber = "STK-PARTIAL-ROUTE",
            PartId = part.Id,
            Part = part,
            PartHistories =
            [
                new PartHistory { Id = 5, AreaId = 3, Action = PartBatchHistoryAction.Acceptance }
            ]
        };
        var line = new Line { Id = 1, Name = "Line 1" };
        var machine = new Machine { Id = 1, Name = "Machine 1" };
        var orderPart = new OrderParts
        {
            Id = 1,
            PartId = part.Id,
            Part = part,
            LineId = line.Id,
            Line = line,
            MachineId = machine.Id,
            Machine = machine,
            OrderPartStks =
            [
                new OrderPartStk { Id = 1, PartBatch = acceptedBatch },
                new OrderPartStk { Id = 2, PartBatch = movedBatch }
            ]
        };
        var partiallyRoutedOrderPart = new OrderParts
        {
            Id = 2,
            PartId = part.Id,
            Part = part,
            LineId = 7,
            MachineId = null,
            OrderPartStks =
            [
                new OrderPartStk { Id = 3, PartBatch = partiallyRoutedBatch }
            ]
        };
        var order = new Order
        {
            Id = 1,
            OrderLotProduct = new OrderLotProduct { ProductId = product.Id, Product = product },
            OrderPoLotId = 1,
            OrderPoLot = new OrderPoLot
            {
                Id = 1,
                OrderPOId = 1,
                OrderPO = new OrderPO { Id = 1, PONumber = "PO-1" },
                OrderLotId = lot.Id,
                OrderLot = lot
            },
            OrderParts = [orderPart, partiallyRoutedOrderPart]
        };

        var otherProductOrder = new Order
        {
            OrderPoLot = order.OrderPoLot,
            OrderLotProduct = new OrderLotProduct { ProductId = 20 }
        };
        var productlessOrder = new Order { OrderPoLot = order.OrderPoLot };

        orderLotServiceMock
            .Setup(service => service.GetByLotNumberAsync("LOT-1"))
            .ReturnsAsync(lot);
        orderRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.Is<Expression<Func<Order, bool>>>(predicate =>
                    predicate.Compile()(order) &&
                    !predicate.Compile()(otherProductOrder) &&
                    !predicate.Compile()(productlessOrder)),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                It.Is<string>(includes =>
                    includes.Contains("PartHistories") &&
                    includes.Contains("OrderLotProduct.Product.ProductParts")),
                false))
            .ReturnsAsync([order]);

        var sut = CreateSut(
            orderRepositoryMock,
            orderLotServiceMock: orderLotServiceMock);

        var result = await sut.GetByLotNumber("LOT-1", 10);

        var detail = Assert.Single(result.Details);
        Assert.Equal(product.Id, result.Product!.Id);
        Assert.Equal(12, detail.ZNumber);
        Assert.Equal(1, detail.ProductPartId);
        Assert.Equal(3, detail.Line?.Id);
        Assert.Equal(4, detail.Machine?.Id);
        Assert.Equal(
            ["STK-ACCEPTED", "STK-MOVED", "STK-PARTIAL-ROUTE"],
            detail.StkList);
    }

    [Theory]
    [InlineData("accepted-used", 1)]
    [InlineData("multiple-positions", 2)]
    [InlineData("accepted-available", 1)]
    [InlineData("fed-other-order", 1)]
    [InlineData("prior-lot-record", 1)]
    [InlineData("highest-id-acceptance", 1)]
    [InlineData("assigned-other-order", 0)]
    [InlineData("same-lot-record", 0)]
    [InlineData("other-part", 0)]
    [InlineData("no-history", 0)]
    [InlineData("warehouse-acceptance", 0)]
    [InlineData("assembly-acceptance", 0)]
    [InlineData("register", 0)]
    [InlineData("finish", 0)]
    [InlineData("delivered", 0)]
    [InlineData("highest-id-delivered", 0)]
    [InlineData("no-requirements", 0)]
    public async Task GetByLotNumber_IncludesOnlyEligibleUnassignedStks(string scenario, int expectedCount)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new AppDbContext(options);
        var repository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lotService = new Mock<IOrderLotService>(MockBehavior.Strict);
        var lot = new OrderLot { Id = 1, LotNumber = "LOT-1" };
        var part = new Part { Id = 11, Code = "PART-11", Name = "Part 11" };
        var requirement = new OrderParts
        {
            Id = 1, PartId = part.Id, Part = part, PartCount = 250, Deficit = 250,
            LineId = 3, Line = new Line { Id = 3, Name = "Line 3" },
            MachineId = 4, Machine = new Machine { Id = 4, Name = "Machine 4" }
        };
        var order = new Order
        {
            Id = 1, Status = OrderStatus.Created, OrderPoLot = CreateOrderPoLot("PO-1"),
            OrderLotProduct = new OrderLotProduct
            {
                ProductId = 10,
                Product = new Product
                {
                    Id = 10, Code = "PRODUCT-10", Name = "Product 10",
                    ProductParts = [CreateSmtProductPart(part.Id)]
                }
            },
            OrderParts = [requirement]
        };
        var batch = new PartBatch
        {
            Id = 1, PartId = scenario == "other-part" ? 22 : part.Id,
            StkNumber = "STK-UNASSIGNED", Status = scenario == "accepted-available" ? "AVAILABLE" : "USED",
            Quantity = 1000,
            PartHistories = [new PartHistory { Id = 1, AreaId = 3, Action = PartBatchHistoryAction.Acceptance }]
        };
        switch (scenario)
        {
            case "multiple-positions":
                order.OrderLotProduct!.Product.ProductParts.Add(CreateSmtProductPart(part.Id, 56, 13));
                break;
            case "no-history": batch.PartHistories.Clear(); break;
            case "warehouse-acceptance": batch.PartHistories.Single().AreaId = 2; break;
            case "assembly-acceptance": batch.PartHistories.Single().AreaId = 4; break;
            case "register":
            case "finish":
            case "delivered":
            case "highest-id-delivered":
                batch.PartHistories.Add(new PartHistory
                {
                    Id = 2,
                    AreaId = scenario is "delivered" or "highest-id-delivered" ? 5 : 3,
                    Action = scenario == "register" ? PartBatchHistoryAction.Register :
                        scenario == "finish" ? PartBatchHistoryAction.Finish : PartBatchHistoryAction.Delivered,
                    CreatedAt = new DateTime(2020, 1, 1)
                });
                batch.PartHistories.First().CreatedAt = new DateTime(2026, 1, 1);
                break;
            case "highest-id-acceptance":
                batch.PartHistories.Single().AreaId = 5;
                batch.PartHistories.Single().Action = PartBatchHistoryAction.Delivered;
                batch.PartHistories.Single().CreatedAt = new DateTime(2026, 1, 1);
                batch.PartHistories.Add(new PartHistory
                {
                    Id = 2, AreaId = 3, Action = PartBatchHistoryAction.Acceptance,
                    CreatedAt = new DateTime(2020, 1, 1)
                });
                break;
            case "assigned-other-order":
                batch.OrderPartStks.Add(new OrderPartStk { Id = 1, OrderPartId = 99, PartBatchId = batch.Id });
                break;
            case "no-requirements": order.OrderParts.Clear(); break;
        }
        context.PartBatches.Add(batch);
        if (scenario is "same-lot-record" or "prior-lot-record")
        {
            context.Smts.Add(new DomainEntites.Smt
            {
                Id = 1, LotId = scenario == "same-lot-record" ? lot.Id : 2,
                PartBatchId = batch.Id, PartBatch = batch, UserId = 42, ProductSelect = string.Empty
            });
        }
        if (scenario == "fed-other-order")
        {
            context.MaterialFeedings.Add(new MaterialFeeding
            {
                Id = 1, OrderId = 99, WorkerId = 42,
                MaterialFeedingItems = [new MaterialFeedingItem { PartBatchId = batch.Id, PartBatch = batch }]
            });
        }
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var originalAssignmentCount = await context.OrderPartStks.CountAsync();
        var originalHistoryCount = await context.PartHistories.CountAsync();
        lotService.Setup(service => service.GetByLotNumberAsync(lot.LotNumber)).ReturnsAsync(lot);
        repository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(), It.IsAny<string>(), false))
            .ReturnsAsync((Expression<Func<Order, bool>> predicate,
                Func<IQueryable<Order>, IOrderedQueryable<Order>> orderBy, string includes, bool tracking) =>
                new[] { order }.Where(predicate.Compile()).ToList());
        var service = CreateSut(repository, dbContext: context, orderLotServiceMock: lotService);

        var result = await service.GetByLotNumber(lot.LotNumber, 10);

        if (expectedCount == 0)
        {
            Assert.Empty(result.Details);
        }
        else if (expectedCount == 2)
        {
            Assert.Equal(new[] { 55, 56 }, result.Details.Select(detail => detail.ProductPartId));
            Assert.All(result.Details, detail => Assert.Equal(batch.StkNumber, Assert.Single(detail.StkList)));
        }
        else
        {
            var detail = Assert.Single(result.Details);
            Assert.Equal(batch.StkNumber, Assert.Single(detail.StkList));
            Assert.Equal(part.Code, detail.InventoryCode);
            Assert.Equal(12, detail.ZNumber);
            Assert.Equal(3, detail.Line?.Id);
            Assert.Equal(4, detail.Machine?.Id);
        }
        Assert.Equal(250, requirement.Deficit);
        Assert.Equal(250, requirement.PartCount);
        Assert.Empty(requirement.OrderPartStks);
        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Equal(originalAssignmentCount, await context.OrderPartStks.CountAsync());
        Assert.Equal(originalHistoryCount, await context.PartHistories.CountAsync());
        Assert.Empty(context.ChangeTracker.Entries());
        repository.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Never);
        repository.Verify(repo => repo.GetAllAsync(
            It.IsAny<Expression<Func<Order, bool>>>(),
            It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
            It.Is<string>(includes => includes.Contains("MaterialFeedings")), false), Times.Never);
    }

    [Theory]
    [InlineData("assigned-only", 1)]
    [InlineData("assigned-recorded-position", 1)]
    [InlineData("recorded-position", 1)]
    [InlineData("recorded-wrong-jet", 0)]
    [InlineData("recorded-wrong-product", 0)]
    [InlineData("assigned-and-current-registration", 1)]
    [InlineData("assigned-and-prior-registration", 1)]
    [InlineData("assigned-then-delivered", 1)]
    [InlineData("active-other-lot", 1)]
    [InlineData("active-without-acceptance", 1)]
    [InlineData("duplicate-prior-registrations", 1)]
    [InlineData("mixed-sources", 2)]
    [InlineData("mixed-with-unassigned", 3)]
    [InlineData("current-lot-only", 0)]
    [InlineData("latest-registration-current-lot", 0)]
    [InlineData("other-part", 0)]
    [InlineData("acceptance-only", 1)]
    [InlineData("finished", 0)]
    [InlineData("latest-register-other-area", 0)]
    [InlineData("accepted-then-delivered", 0)]
    [InlineData("wrong-product", 0)]
    [InlineData("wrong-jet", 0)]
    [InlineData("wrong-line", 0)]
    [InlineData("wrong-machine", 0)]
    [InlineData("missing-source-orders", 0)]
    [InlineData("missing-source-routing", 0)]
    [InlineData("missing-source-line", 0)]
    [InlineData("missing-source-machine", 0)]
    [InlineData("duplicate-source-orders", 1)]
    [InlineData("conflicting-source-orders", 0)]
    [InlineData("ambiguous-source-routing", 0)]
    [InlineData("ambiguous-target-routing", 1)]
    [InlineData("fed-only", 0)]
    [InlineData("fed-and-assigned", 1)]
    [InlineData("fed-no-acceptance", 0)]
    [InlineData("fed-then-delivered", 0)]
    [InlineData("fed-other-part", 0)]
    [InlineData("fed-other-product", 0)]
    [InlineData("fed-other-lot", 0)]
    [InlineData("fed-mixed-reuse", 1)]
    public async Task GetByLotNumber_CombinesAssignedAcceptedAndActivePriorLotStks(
        string scenario, int expectedStkCount)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var dbContext = new AppDbContext(options);
        var orderRepository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lotService = new Mock<IOrderLotService>(MockBehavior.Strict);
        var lot = new OrderLot { Id = 1, LotNumber = "LOT-1" };
        var part = new Part { Id = 11, Code = "PART-11", Name = "Part 11" };
        var batch = new PartBatch
        {
            Id = 1,
            PartId = scenario is "other-part" or "fed-other-part" ? 22 : part.Id,
            StkNumber = "STK-REUSED",
            Status = "USED",
            PartHistories =
            [
                new PartHistory { Id = 1, AreaId = 3, Action = PartBatchHistoryAction.Acceptance },
                new PartHistory { Id = 2, AreaId = 3, Action = PartBatchHistoryAction.Register }
            ]
        };
        switch (scenario)
        {
            case "fed-no-acceptance":
            case "active-without-acceptance":
                batch.PartHistories.Remove(batch.PartHistories.First());
                break;
            case "acceptance-only":
                batch.PartHistories.Remove(batch.PartHistories.Last());
                break;
            case "finished":
                batch.PartHistories.Add(new PartHistory { Id = 3, AreaId = 3, Action = PartBatchHistoryAction.Finish });
                break;
            case "latest-register-other-area":
                batch.PartHistories.Last().AreaId = 4;
                break;
            case "fed-then-delivered":
            case "accepted-then-delivered":
            case "assigned-then-delivered":
                batch.PartHistories.Add(new PartHistory { Id = 3, AreaId = 5, Action = PartBatchHistoryAction.Delivered });
                break;
        }

        var orderPart = new OrderParts
        {
            Id = 1,
            PartId = part.Id,
            Part = part,
            PartCount = 250,
            Deficit = 250,
            LineId = 3,
            Line = new Line { Id = 3, Name = "Line 3" },
            MachineId = 4,
            Machine = new Machine { Id = 4, Name = "Machine 4" }
        };
        if (scenario is "assigned-only" or "assigned-and-current-registration" or
            "assigned-and-prior-registration" or "assigned-then-delivered" or "fed-and-assigned" or "assigned-recorded-position")
        {
            orderPart.OrderPartStks.Add(new OrderPartStk { PartBatchId = batch.Id, PartBatch = batch });
        }
        if (scenario is "mixed-sources" or "mixed-with-unassigned")
        {
            orderPart.OrderPartStks.Add(new OrderPartStk
            {
                PartBatchId = 2,
                PartBatch = new PartBatch
                {
                    Id = 2, PartId = part.Id, StkNumber = "STK-FED", Status = "USED",
                    PartHistories =
                    [
                        new PartHistory { Id = 10, AreaId = 3, Action = PartBatchHistoryAction.Acceptance }
                    ]
                }
            });
        }
        var originalAssignmentCount = orderPart.OrderPartStks.Count;
        var order = new Order
        {
            Id = 1,
            Status = OrderStatus.Created,
            OrderPoLot = CreateOrderPoLot("PO-1"),
            OrderLotProduct = new OrderLotProduct
            {
                ProductId = 10,
                Product = new Product
                {
                    Id = 10, Code = "PRODUCT-10", Name = "Product 10",
                    ProductParts =
                    [
                        CreateSmtProductPart(part.Id)
                    ]
                }
            },
            OrderParts = [orderPart]
        };
        if (scenario == "assigned-recorded-position")
            order.OrderLotProduct!.Product.ProductParts.Add(CreateSmtProductPart(part.Id, 56, 13));
        Order? otherFeedingOrder = null;
        if (scenario.StartsWith("fed-", StringComparison.Ordinal))
        {
            if (scenario is "fed-other-product" or "fed-other-lot")
            {
                otherFeedingOrder = new Order
                {
                    Id = 3,
                    OrderPoLot = scenario == "fed-other-lot" ? CreateOrderPoLot("PO-OTHER", "LOT-OTHER", 3) : order.OrderPoLot,
                    OrderLotProduct = new OrderLotProduct { ProductId = scenario == "fed-other-product" ? 20 : 10 },
                    OrderParts = [new OrderParts { PartId = part.Id }]
                };
            }
            var fedBatch = scenario == "fed-mixed-reuse" ? new PartBatch
            {
                Id = 2, PartId = part.Id, StkNumber = "STK-FED",
                PartHistories = [new PartHistory { Id = 10, AreaId = 3, Action = PartBatchHistoryAction.Acceptance }]
            } : batch;
            (otherFeedingOrder ?? order).MaterialFeedings.Add(new MaterialFeeding
            {
                MaterialFeedingItems = [new MaterialFeedingItem { PartBatchId = fedBatch.Id, PartBatch = fedBatch }]
            });
        }
        var sourcePart = new OrderParts { PartId = part.Id, LineId = 3, MachineId = 4 };
        var sourceBom = CreateSmtProductPart(part.Id);
        var sourceOrder = new Order
        {
            Id = 2,
            OrderPoLot = CreateOrderPoLot("PO-OLD", "LOT-OLD", 2),
            OrderLotProduct = new OrderLotProduct
            {
                ProductId = 10,
                Product = new Product { Id = 10, ProductParts = [sourceBom] }
            },
            OrderParts = [sourcePart]
        };
        switch (scenario)
        {
            case "wrong-product": sourceOrder.OrderLotProduct.ProductId = 20; break;
            case "wrong-jet": sourceBom.JetNumber = 99; break;
            case "wrong-line": sourcePart.LineId = sourceBom.LineId = 9; break;
            case "wrong-machine": sourcePart.MachineId = sourceBom.MachineId = 9; break;
            case "missing-source-routing": sourceOrder.OrderLotProduct.Product.ProductParts.Clear(); break;
            case "missing-source-line": sourcePart.LineId = sourceBom.LineId = null; break;
            case "missing-source-machine": sourcePart.MachineId = sourceBom.MachineId = null; break;
            case "ambiguous-source-routing":
                sourceOrder.OrderLotProduct.Product.ProductParts.Add(
                    new ProductPart { PartId = part.Id, JetNumber = 13, LineId = 3, MachineId = 4 });
                break;
            case "ambiguous-target-routing":
                order.OrderLotProduct!.Product.ProductParts.Add(CreateSmtProductPart(part.Id, 56, 13));
                break;
        }
        var allOrders = new List<Order> { order };
        if (otherFeedingOrder != null)
            allOrders.Add(otherFeedingOrder);
        if (scenario != "missing-source-orders")
            allOrders.Add(sourceOrder);
        if (scenario is "duplicate-source-orders" or "conflicting-source-orders")
        {
            allOrders.Add(new Order
            {
                Id = 3,
                OrderPoLot = sourceOrder.OrderPoLot,
                OrderLotProduct = scenario == "duplicate-source-orders"
                    ? sourceOrder.OrderLotProduct
                    : new OrderLotProduct
                    {
                        ProductId = 20,
                        Product = new Product { Id = 20, ProductParts = [sourceBom] }
                    },
                OrderParts = [new OrderParts { PartId = part.Id, LineId = 3, MachineId = 4 }]
            });
        }
        lotService.Setup(service => service.GetByLotNumberAsync(lot.LotNumber)).ReturnsAsync(lot);
        orderRepository.Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                It.IsAny<string>(), false))
            .ReturnsAsync((Expression<Func<Order, bool>> predicate,
                Func<IQueryable<Order>, IOrderedQueryable<Order>> orderBy, string includes, bool tracking) =>
                allOrders.Where(predicate.Compile()).ToList());

        if (scenario == "mixed-with-unassigned")
        {
            dbContext.PartBatches.Add(new PartBatch
            {
                Id = 3, PartId = part.Id, StkNumber = "STK-UNASSIGNED", Status = "USED",
                PartHistories = [new PartHistory { Id = 20, AreaId = 3, Action = PartBatchHistoryAction.Acceptance }]
            });
        }
        if (scenario != "assigned-only" &&
            (!scenario.StartsWith("fed-", StringComparison.Ordinal) || scenario == "fed-mixed-reuse"))
        {
            var recordedPosition = scenario.StartsWith("recorded-", StringComparison.Ordinal) || scenario == "assigned-recorded-position"
                ? CreateSmtProductPart(part.Id, scenario == "assigned-recorded-position" ? 55 : 80,
                    scenario == "recorded-wrong-jet" ? 99 : 12) : null;
            if (recordedPosition != null && scenario == "recorded-wrong-product")
                recordedPosition.ProductId = 20;
            if (scenario.StartsWith("recorded-", StringComparison.Ordinal))
                sourceOrder.OrderLotProduct.Product.ProductParts.Clear();
            dbContext.Smts.Add(new DomainEntites.Smt
            {
                Id = 1,
                ProductPartId = recordedPosition?.Id,
                ProductPart = recordedPosition,
                LotId = scenario is "current-lot-only" or "assigned-and-current-registration" or "assigned-recorded-position" ? lot.Id : 2,
                PartBatchId = batch.Id,
                PartBatch = batch,
                UserId = 42,
                ProductSelect = string.Empty
            });
            if (scenario is "duplicate-prior-registrations" or "latest-registration-current-lot")
            {
                dbContext.Smts.Add(new DomainEntites.Smt
                {
                    Id = 2,
                    LotId = scenario == "latest-registration-current-lot" ? lot.Id : 2,
                    PartBatchId = batch.Id,
                    PartBatch = batch,
                    UserId = 42,
                    ProductSelect = string.Empty
                });
            }
            await dbContext.SaveChangesAsync();
            dbContext.ChangeTracker.Clear();
        }

        var sut = CreateSut(orderRepository, dbContext: dbContext, orderLotServiceMock: lotService);
        var result = await sut.GetByLotNumber(lot.LotNumber, 10);

        Assert.Equal(10, result.Product!.Id);
        if (expectedStkCount == 0)
        {
            Assert.Empty(result.Details);
        }
        else
        {
            var detail = Assert.Single(result.Details);
            Assert.Equal(part.Code, detail.InventoryCode);
            Assert.Equal(part.Name, detail.PartNumber);
            Assert.Equal(12, detail.ZNumber);
            Assert.Equal(3, detail.Line?.Id);
            Assert.Equal(4, detail.Machine?.Id);
            Assert.Equal(expectedStkCount, detail.StkList.Count);
            Assert.Contains(batch.StkNumber, detail.StkList);
            if (scenario is "mixed-sources" or "mixed-with-unassigned")
                Assert.Contains("STK-FED", detail.StkList);
            if (scenario == "mixed-with-unassigned")
                Assert.Contains("STK-UNASSIGNED", detail.StkList);
            if (scenario == "fed-mixed-reuse")
                Assert.DoesNotContain("STK-FED", detail.StkList);
        }
        Assert.Equal(250, orderPart.Deficit);
        Assert.Equal(250, orderPart.PartCount);
        Assert.Equal(originalAssignmentCount, orderPart.OrderPartStks.Count);
        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Empty(dbContext.ChangeTracker.Entries());
        orderRepository.Verify(repository => repository.GetAllAsync(
            It.IsAny<Expression<Func<Order, bool>>>(),
            It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
            It.Is<string>(includes => includes.Contains("MaterialFeedings")), false), Times.Never);
        orderRepository.Verify(repository => repository.UpdateAsync(It.IsAny<Order>()), Times.Never);
    }
}
