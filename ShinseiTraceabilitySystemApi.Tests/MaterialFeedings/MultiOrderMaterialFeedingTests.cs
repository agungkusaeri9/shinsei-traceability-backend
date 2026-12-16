using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.MaterialFeedings;

public class MultiOrderMaterialFeedingTests
{
    private sealed class Fixture : IDisposable
    {
        public AppDbContext Context { get; }
        public Mock<IOrderRepository> Orders { get; } = new(MockBehavior.Strict);
        public Mock<IPartBatchRepository> Batches { get; } = new(MockBehavior.Strict);
        public Mock<IPartHistoryService> History { get; } = new(MockBehavior.Strict);
        public HashSet<string> WarehouseStks { get; } = [];
        public MaterialFeedingService Service { get; }
        public DateTime ProcessedDate { get; } = new(2026, 12, 1);

        public Fixture(int quantity = 1000, int firstDeficit = 400, int secondDeficit = 400)
        {
            Context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);
            var part = new Part { Id = 11, Name = "Part 11", Code = "PART-11", Qty = 1000 };
            var poLot = new OrderPoLot
            {
                OrderPO = new OrderPO { PONumber = "PO-1" },
                OrderLot = new OrderLot { LotNumber = "LOT-1" }
            };
            Context.Users.Add(new User
            {
                Id = 42, Name = "Operator", Code = "USER-42", Username = "operator", Password = "unused-test-value",
                Role = new Role { Name = "Operator" }
            });
            foreach (var (id, deficit) in new[] { (1, firstDeficit), (2, secondDeficit) })
            {
                Context.Orders.Add(new Order
                {
                    Id = id, OrderNumber = $"ORD-{id}", OrderType = "PART", OrderPoLot = poLot,
                    OrderParts = [new OrderParts { Part = part, PartCount = Math.Max(deficit, 1000), Deficit = deficit }]
                });
            }
            Context.SaveChanges();
            AddBatch(1, quantity);
            Context.ChangeTracker.Clear();
            var orderRepository = new OrderRepository(Context);
            var batchRepository = new PartBatchRepository(Context);
            Orders.Setup(repo => repo.GetAllAsync(It.IsAny<Expression<Func<Order, bool>>>(),
                    It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(), "", false))
                .Returns((Expression<Func<Order, bool>> filter,
                    Func<IQueryable<Order>, IOrderedQueryable<Order>> orderBy, string includes, bool tracking) =>
                    orderRepository.GetAllAsync(filter, orderBy, includes, tracking));
            Orders.Setup(repo => repo.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
                .Returns((List<int> ids) => Context.Orders.Where(order => ids.Contains(order.Id)).OrderBy(order => order.Id).ToListAsync());
            Orders.Setup(repo => repo.UpdateAsync(It.IsAny<Order>())).Returns((Order order) => orderRepository.UpdateAsync(order));
            Batches.Setup(repo => repo.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
                .Returns((List<int> ids) => Context.PartBatches.Where(batch => ids.Contains(batch.Id)).OrderBy(batch => batch.Id).ToListAsync());
            Batches.Setup(repo => repo.UpdateAsync(It.IsAny<PartBatch>())).Returns((PartBatch batch) => batchRepository.UpdateAsync(batch));
            History.Setup(service => service.IsWarehouseStockInAsync(It.IsAny<string>()))
                .ReturnsAsync((string stk) => WarehouseStks.Contains(stk));
            History.Setup(service => service.GetLatestByStkNumberAsync(It.IsAny<string>()))
                .ReturnsAsync(new PartHistoryDto { AreaId = 2 });
            History.Setup(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
                .Returns<PartHistoryCreateDto>(async dto =>
                {
                    var batch = await Context.PartBatches.SingleAsync(batch => batch.StkNumber == dto.StkNumber);
                    Context.PartHistories.Add(new PartHistory
                    {
                        PartBatchId = batch.Id, AreaId = dto.AreaId, Action = dto.Action, Remarks = dto.Remark
                    });
                    await Context.SaveChangesAsync();
                    return new PartHistoryDto();
                });
            Service = new MaterialFeedingService(new MaterialFeedingRepository(Context), Batches.Object, Orders.Object,
                new Mock<IOrderItemRepository>().Object, new Mock<IUserRepository>().Object,
                new GenericRepository<OrderParts>(Context), Context,
                Mock.Of<ICurrentUserService>(user => user.UserId == 42), History.Object);
        }

        public PartBatch AddBatch(int id, int quantity, int partId = 11)
        {
            var batch = new PartBatch
            {
                Id = id, PartId = partId, Quantity = quantity, Status = "AVAILABLE", StkNumber = $"STK-{id}",
                ReceivedDate = ProcessedDate.AddDays(id), ExpiredDate = ProcessedDate.AddYears(1)
            };
            Context.PartBatches.Add(batch);
            Context.SaveChanges();
            WarehouseStks.Add(batch.StkNumber);
            return batch;
        }

        public MaterialFeedingCreateByOrderNumbersDto Request(params int[] ids) => new()
        {
            OrderNumbers = ["ORD-1", "ORD-2"], ProcessedDate = ProcessedDate,
            MaterialFeedingItems = ids.Select(id => new MaterialFeedingItemCreateDto { PartBatchId = id }).ToList()
        };

        public void Dispose() => Context.Dispose();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PartialFeeding_TwoOfFiveStksLeavesThreeAvailable(bool retryFeeding)
    {
        using var fixture = new Fixture(quantity: 400, firstDeficit: 1000, secondDeficit: 1000);
        var part = await fixture.Context.Parts.SingleAsync();
        part.Qty = 400;
        await fixture.Context.SaveChangesAsync();
        for (var id = 2; id <= 5; id++)
            fixture.AddBatch(id, 400);
        fixture.Context.ChangeTracker.Clear();

        var orderService = new OrderService(
            new OrderRepository(fixture.Context),
            Mock.Of<ILineRepository>(),
            Mock.Of<IMachineRepository>(),
            Mock.Of<ICustomerRepository>(),
            Mock.Of<IProductRepository>(),
            Mock.Of<IPartRepository>(),
            Mock.Of<IProductPartRepository>(),
            Mock.Of<IPCBModelRepository>(),
            new PartBatchRepository(fixture.Context),
            Mock.Of<IAreaService>(),
            NullLogger<OrderService>.Instance,
            fixture.Context,
            Mock.Of<ICurrentUserService>(),
            Mock.Of<IOrderLotService>(),
            Mock.Of<IGenericRepository<OrderPO>>(),
            fixture.History.Object);
        var initial = await orderService.GetByLotNumbersAsync(["LOT-1"]);
        Assert.Equal(5, initial.AvailableParts.Count);
        Assert.Empty(initial.MissingParts);

        await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 2));
        fixture.Context.ChangeTracker.Clear();
        if (retryFeeding)
        {
            await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 2));
            fixture.Context.ChangeTracker.Clear();
        }

        var refreshed = await orderService.GetByLotNumbersAsync(["LOT-1"]);

        Assert.Equal(2000, await fixture.Context.OrderParts.SumAsync(row => row.PartCount));
        Assert.Equal(1200, await fixture.Context.OrderParts.SumAsync(row => row.Deficit));
        Assert.Equal(800, await fixture.Context.MaterialFeedingItems.SumAsync(item => item.AllocatedQuantity));
        Assert.Equal(2, await fixture.Context.MaterialFeedingItems.CountAsync());
        Assert.Equal(2, await fixture.Context.PartHistories.CountAsync());
        Assert.Equal(new[] { 3, 4, 5 }, refreshed.AvailableParts.Select(item => item.PartId));
        Assert.Empty(refreshed.MissingParts);
        Assert.Equal(2, refreshed.Orders.Sum(order => order.FinishParts.Count));
    }

    [Theory]
    [InlineData(1000, 400, 400, 0, 200)]
    [InlineData(500, 400, 100, 300, 0)]
    public async Task SharedBatch_AllocatesInRequestOrderAndRecordsSurplusOnce(
        int quantity, int firstAllocation, int secondAllocation, int remainingDeficit, int surplus)
    {
        using var fixture = new Fixture(quantity);
        var request = fixture.Request(1);
        request.OrderNumbers = ["ORD-2", "ORD-1"];

        var result = await fixture.Service.CreateByOrderNumbersAsync(request);

        Assert.Equal(new[] { 2, 1 }, result.Select(feeding => feeding.OrderId));
        var first = Assert.Single(result[0].MaterialFeedingItems);
        var second = Assert.Single(result[1].MaterialFeedingItems);
        Assert.Equal(firstAllocation, first.Quantity);
        Assert.Equal(0, first.Surplus);
        Assert.Equal(secondAllocation, second.Quantity);
        Assert.Equal(surplus, second.Surplus);
        Assert.Equal(quantity, first.Quantity + second.Quantity + second.Surplus);
        Assert.Equal(remainingDeficit, (await fixture.Context.OrderParts.SingleAsync(part => part.OrderId == 1)).Deficit);
        Assert.Equal(0, (await fixture.Context.OrderParts.SingleAsync(part => part.OrderId == 2)).Deficit);
        Assert.Equal(remainingDeficit == 0 ? OrderStatus.MaterialFeeding : OrderStatus.Partial,
            (await fixture.Context.Orders.FindAsync(1))!.Status);
        Assert.Equal("Used", (await fixture.Context.PartBatches.FindAsync(1))!.Status);
        var history = Assert.Single(await fixture.Context.PartHistories.ToListAsync());
        Assert.Equal(PartBatchHistoryAction.StockOut, history.Action);
        Assert.Equal(2, history.AreaId);
        Assert.All(result, feeding => Assert.Equal(42, fixture.Context.MaterialFeedings.Find(feeding.Id)!.WorkerId));
        Assert.Empty(await fixture.Context.OrderPartStks.ToListAsync());
        fixture.Orders.Verify(repo => repo.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 1, 2 }))), Times.Once);
    }

    [Fact]
    public async Task RetryAndAppend_DoNotAllocateOldBatchesOrCreateDuplicateStockOuts()
    {
        using var fixture = new Fixture(500);
        await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 1));
        fixture.Context.ChangeTracker.Clear();
        await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1));
        fixture.AddBatch(2, 500);
        fixture.Context.ChangeTracker.Clear();

        var result = await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 2, 2));
        fixture.Context.ChangeTracker.Clear();
        await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 2));

        Assert.Equal(2, await fixture.Context.MaterialFeedings.CountAsync());
        Assert.Equal(3, await fixture.Context.MaterialFeedingItems.CountAsync());
        Assert.Equal(2, await fixture.Context.PartHistories.CountAsync());
        Assert.Equal(800, result.Sum(feeding => feeding.MaterialFeedingItems.Sum(item => item.Quantity)));
        Assert.Equal(200, result.Sum(feeding => feeding.MaterialFeedingItems.Sum(item => item.Surplus ?? 0)));
        Assert.All(await fixture.Context.OrderParts.ToListAsync(), part => Assert.Equal(0, part.Deficit));
        fixture.Batches.Verify(repo => repo.GetByIdsWithLockAsync(It.IsAny<List<int>>()), Times.Exactly(2));
    }

    [Fact]
    public async Task MultipleRequirementRows_ConsumeEachBatchOnlyOnce()
    {
        using var fixture = new Fixture();
        fixture.Context.OrderParts.Add(new OrderParts { OrderId = 1, PartId = 11, PartCount = 300, Deficit = 300, MachineId = 7 });
        await fixture.Context.SaveChangesAsync();
        fixture.Context.ChangeTracker.Clear();

        var result = await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1));

        Assert.Equal(700, Assert.Single(result[0].MaterialFeedingItems).Quantity);
        Assert.Equal(300, Assert.Single(result[1].MaterialFeedingItems).Quantity);
        Assert.Equal(100, (await fixture.Context.OrderParts.SingleAsync(part => part.OrderId == 2)).Deficit);
        Assert.All(await fixture.Context.OrderParts.Where(part => part.OrderId == 1).ToListAsync(), part => Assert.Equal(0, part.Deficit));
        Assert.Equal(2300, await fixture.Context.OrderParts.SumAsync(part => part.PartCount));
    }

    [Fact]
    public async Task MultipleBatches_AllocateOldestReceivedFirst()
    {
        using var fixture = new Fixture();
        var older = fixture.AddBatch(2, 500);
        older.ReceivedDate = fixture.ProcessedDate.AddDays(-1);
        await fixture.Context.SaveChangesAsync();
        fixture.Context.ChangeTracker.Clear();

        var result = await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 2));

        Assert.Equal(2, Assert.Single(result[0].MaterialFeedingItems).PartBatchId);
        var last = Assert.Single(result[1].MaterialFeedingItems, item => item.PartBatchId == 1);
        Assert.Equal(300, last.Quantity);
        Assert.Equal(700, last.Surplus);
    }

    [Fact]
    public async Task LargeQuantities_DoNotOverflowAcrossOrdersAndBatches()
    {
        using var fixture = new Fixture(1_500_000_000, 1_700_000_000, 1_700_000_000);
        fixture.AddBatch(2, 1_500_000_000);
        fixture.Context.ChangeTracker.Clear();

        var result = await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 2));

        Assert.Equal(3_000_000_000L, result.SelectMany(feeding => feeding.MaterialFeedingItems).Sum(item => (long)item.Quantity));
        Assert.Equal(400_000_000, (await fixture.Context.OrderParts.SingleAsync(part => part.OrderId == 2)).Deficit);
        Assert.Equal(2, await fixture.Context.PartHistories.CountAsync());
    }

    [Fact]
    public async Task DifferentParts_AreAllocatedOnlyToTheirMatchingOrders()
    {
        using var fixture = new Fixture();
        var secondPart = new Part { Id = 22, Code = "PART-22", Name = "Part 22" };
        fixture.Context.Parts.Add(secondPart);
        (await fixture.Context.OrderParts.SingleAsync(part => part.OrderId == 2)).Part = secondPart;
        await fixture.Context.SaveChangesAsync();
        fixture.AddBatch(2, 500, secondPart.Id);
        fixture.Context.ChangeTracker.Clear();

        var result = await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 2));

        Assert.Equal(1, Assert.Single(result[0].MaterialFeedingItems).PartBatchId);
        Assert.Equal(2, Assert.Single(result[1].MaterialFeedingItems).PartBatchId);
        Assert.Equal(600, result[0].MaterialFeedingItems[0].Surplus);
        Assert.Equal(100, result[1].MaterialFeedingItems[0].Surplus);
        Assert.Equal("Material Feeding for Order IDs 1", (await fixture.Context.PartHistories.SingleAsync(history => history.PartBatchId == 1)).Remarks);
        Assert.Equal("Material Feeding for Order IDs 2", (await fixture.Context.PartHistories.SingleAsync(history => history.PartBatchId == 2)).Remarks);
    }

    [Fact]
    public async Task SurplusCannotBeReusedForAnotherOrder()
    {
        using var fixture = new Fixture();
        var first = fixture.Request(1);
        first.OrderNumbers = ["ORD-1"];
        await fixture.Service.CreateByOrderNumbersAsync(first);
        fixture.Context.ChangeTracker.Clear();
        var second = fixture.Request(1);
        second.OrderNumbers = ["ORD-2"];

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.CreateByOrderNumbersAsync(second));

        Assert.Equal(400, (await fixture.Context.OrderParts.SingleAsync(part => part.OrderId == 2)).Deficit);
        Assert.Equal(600, (await fixture.Context.MaterialFeedingItems.SingleAsync()).Surplus);
        Assert.Equal(1, await fixture.Context.PartHistories.CountAsync());
    }

    [Fact]
    public async Task DuplicateStoredOrderNumbers_AreRejectedBeforeFeeding()
    {
        using var fixture = new Fixture();
        fixture.Context.Orders.Add(new Order
        {
            Id = 3, OrderNumber = "ORD-1", OrderType = "PART",
            OrderPoLotId = (await fixture.Context.Orders.FindAsync(1))!.OrderPoLotId
        });
        await fixture.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1)));

        Assert.Equal(0, await fixture.Context.MaterialFeedings.CountAsync());
        fixture.Orders.Verify(repo => repo.GetByIdsWithLockAsync(It.IsAny<List<int>>()), Times.Never);
    }

    [Fact]
    public async Task FullySatisfiedOrders_RecordEntireBatchAsSurplusWithoutReusingIt()
    {
        using var fixture = new Fixture(1000, 0, 0);

        var result = await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1));

        Assert.Empty(result[0].MaterialFeedingItems);
        var item = Assert.Single(result[1].MaterialFeedingItems);
        Assert.Equal(0, item.Quantity);
        Assert.Equal(1000, item.Surplus);
        Assert.Equal("Used", (await fixture.Context.PartBatches.FindAsync(1))!.Status);
    }

    [Theory]
    [InlineData("used")]
    [InlineData("expired")]
    [InlineData("not-warehouse")]
    [InlineData("zero-quantity")]
    [InlineData("negative-quantity")]
    [InlineData("unrequired")]
    public async Task InvalidNewBatch_RejectsBeforePersistingAnyAllocation(string invalidCase)
    {
        using var fixture = new Fixture();
        var invalid = fixture.AddBatch(2, 1000);
        switch (invalidCase)
        {
            case "used": invalid.Status = "Used"; break;
            case "expired": invalid.ExpiredDate = fixture.ProcessedDate.AddDays(-1); break;
            case "not-warehouse": fixture.WarehouseStks.Remove(invalid.StkNumber); break;
            case "zero-quantity": invalid.Quantity = 0; break;
            case "negative-quantity": invalid.Quantity = -1; break;
            case "unrequired": invalid.PartId = 99; break;
        }
        await fixture.Context.SaveChangesAsync();
        fixture.Context.ChangeTracker.Clear();

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1, 2)));

        Assert.Equal(0, await fixture.Context.MaterialFeedings.CountAsync());
        Assert.Equal(0, await fixture.Context.MaterialFeedingItems.CountAsync());
        Assert.Equal(0, await fixture.Context.PartHistories.CountAsync());
        Assert.All(await fixture.Context.OrderParts.ToListAsync(), part => Assert.Equal(400, part.Deficit));
        Assert.Equal("AVAILABLE", (await fixture.Context.PartBatches.FindAsync(1))!.Status);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("empty")]
    [InlineData("blank")]
    [InlineData("null-entry")]
    public async Task InvalidOrderNumbers_AreRejectedBeforeLookup(string invalidCase)
    {
        using var fixture = new Fixture();
        var request = fixture.Request(1);
        request.OrderNumbers = invalidCase switch
        {
            "null" => null!, "empty" => [], "blank" => ["ORD-1", " "], _ => [null!]
        };

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.CreateByOrderNumbersAsync(request));

        fixture.Orders.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("null")]
    [InlineData("invalid-id")]
    [InlineData("null-item")]
    public async Task InvalidItems_AreRejectedBeforeLookup(string invalidCase)
    {
        using var fixture = new Fixture();
        var request = fixture.Request(1);
        request.MaterialFeedingItems = invalidCase switch
        {
            "empty" => [], "null" => null!, "invalid-id" => [new() { PartBatchId = 0 }], _ => [null!]
        };
        if (invalidCase is "empty" or "null")
            await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.CreateByOrderNumbersAsync(request));
        else
            await Assert.ThrowsAsync<ArgumentException>(() => fixture.Service.CreateByOrderNumbersAsync(request));
        fixture.Orders.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DuplicateInput_DoesNotMultiplyRequirements()
    {
        using var fixture = new Fixture();
        var request = fixture.Request(1, 1);
        request.OrderNumbers = [" ORD-1 ", "ORD-1", "ord-1", "ORD-2"];

        var result = await fixture.Service.CreateByOrderNumbersAsync(request);

        Assert.Equal(2, result.Count);
        Assert.Equal(800, result.SelectMany(feeding => feeding.MaterialFeedingItems).Sum(item => item.Quantity));
        Assert.Equal(1, await fixture.Context.PartHistories.CountAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MissingOrderOrBatch_DoesNotPersistFeeding(bool missingBatch)
    {
        using var fixture = new Fixture();
        var request = fixture.Request(missingBatch ? 999 : 1);
        if (!missingBatch) request.OrderNumbers.Add("MISSING");

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.Service.CreateByOrderNumbersAsync(request));

        Assert.Equal(0, await fixture.Context.MaterialFeedings.CountAsync());
        Assert.Equal(0, await fixture.Context.PartHistories.CountAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AllocationAwareFeeding_CannotBeReplacedOrDeleted(bool delete)
    {
        using var fixture = new Fixture();
        var created = await fixture.Service.CreateByOrderNumbersAsync(fixture.Request(1));
        fixture.Context.ChangeTracker.Clear();
        if (delete)
            await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.DeleteAsync(created[0].Id));
        else
            await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.UpdateAsync(created[0].Id,
                new MaterialFeedingUpdateDto { OrderId = 1, WorkerId = 42, ProcessedDate = fixture.ProcessedDate }));

        Assert.Equal(2, await fixture.Context.MaterialFeedingItems.CountAsync());
        Assert.Equal(800, await fixture.Context.MaterialFeedingItems.SumAsync(item => item.AllocatedQuantity));
    }

    [Fact]
    public async Task LegacyItems_KeepUnknownQuantitiesNullAndRemainDeletable()
    {
        using var fixture = new Fixture();
        var legacy = new MaterialFeeding
        {
            OrderId = 1, WorkerId = 42, ProcessedDate = fixture.ProcessedDate,
            MaterialFeedingItems = [new MaterialFeedingItem { PartBatchId = 1 }]
        };
        fixture.Context.MaterialFeedings.Add(legacy);
        await fixture.Context.SaveChangesAsync();
        fixture.Context.ChangeTracker.Clear();

        var dto = await fixture.Service.GetByIdAsync(legacy.Id);
        var item = Assert.Single(dto.MaterialFeedingItems);
        Assert.Equal(1000, item.Quantity);
        Assert.Null(item.Surplus);
        Assert.Null((await fixture.Context.MaterialFeedingItems.SingleAsync()).AllocatedQuantity);
        await fixture.Service.DeleteAsync(legacy.Id);
        Assert.Equal(0, await fixture.Context.MaterialFeedings.CountAsync());
    }

    [Fact]
    public async Task HistoryFailure_RollsBackTransactionWithoutCommitting()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var context = new Mock<AppDbContext>(options, null!) { CallBase = true };
        var transaction = new Mock<IDbContextTransaction>();
        var database = new Mock<DatabaseFacade>(context.Object);
        database.Setup(db => db.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transaction.Object);
        context.SetupGet(db => db.Database).Returns(database.Object);
        var repository = new Mock<IMaterialFeedingRepository>();
        var orders = new Mock<IOrderRepository>();
        var batches = new Mock<IPartBatchRepository>();
        var requirements = new Mock<IGenericRepository<OrderParts>>();
        var history = new Mock<IPartHistoryService>();
        var order = new Order { Id = 1, OrderNumber = "ORD-1" };
        orders.Setup(repo => repo.GetAllAsync(It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(), "", false)).ReturnsAsync([order]);
        orders.Setup(repo => repo.GetByIdsWithLockAsync(It.IsAny<List<int>>())).ReturnsAsync([order]);
        batches.Setup(repo => repo.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync([new PartBatch { Id = 1, PartId = 11, Quantity = 1000, StkNumber = "STK-1", Status = "AVAILABLE" }]);
        requirements.Setup(repo => repo.GetAllAsync(It.IsAny<Expression<Func<OrderParts, bool>>>(),
                It.IsAny<Func<IQueryable<OrderParts>, IOrderedQueryable<OrderParts>>>(), "", true))
            .ReturnsAsync([new OrderParts { OrderId = 1, PartId = 11, Deficit = 400 }]);
        repository.Setup(repo => repo.AddAsync(It.IsAny<MaterialFeeding>())).ReturnsAsync((MaterialFeeding feeding) => feeding);
        history.Setup(service => service.IsWarehouseStockInAsync("STK-1")).ReturnsAsync(true);
        history.Setup(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .ThrowsAsync(new InvalidOperationException("History failure"));
        using var dbContext = context.Object;
        var service = new MaterialFeedingService(repository.Object, batches.Object, orders.Object,
            new Mock<IOrderItemRepository>().Object, new Mock<IUserRepository>().Object, requirements.Object,
            dbContext, Mock.Of<ICurrentUserService>(user => user.UserId == 42), history.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateByOrderNumbersAsync(new()
        {
            OrderNumbers = ["ORD-1"], MaterialFeedingItems = [new() { PartBatchId = 1 }]
        }));

        transaction.Verify(tx => tx.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        transaction.Verify(tx => tx.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
