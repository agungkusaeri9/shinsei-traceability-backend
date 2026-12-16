using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Migrations;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using DomainPrinterConfig = ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig;

namespace ShinseiTraceabilitySystemApi.Tests.SmtTests;

public class SmtLotTests
{
    private static SmtService CreateService(
        Mock<ISmtRepository> smts,
        Mock<IOrderRepository>? orders = null,
        Mock<IPartHistoryService>? histories = null,
        Mock<IPrinterService>? printer = null,
        Mock<IPrinterConfigRepository>? printerConfig = null)
    {
        return new SmtService(
            smts.Object,
            (orders ?? new Mock<IOrderRepository>(MockBehavior.Strict)).Object,
            new Mock<IPartBatchRepository>(MockBehavior.Strict).Object,
            (histories ?? new Mock<IPartHistoryService>(MockBehavior.Strict)).Object,
            (printer ?? new Mock<IPrinterService>(MockBehavior.Strict)).Object,
            (printerConfig ?? new Mock<IPrinterConfigRepository>(MockBehavior.Strict)).Object,
            Mock.Of<ICurrentUserService>(user => user.UserId == 42),
            NullLogger<SmtService>.Instance);
    }

    private static Order CreateOrder(int id, int lotId, int partId, string status = OrderStatus.Created)
    {
        return new Order
        {
            Id = id,
            Status = status,
            OrderPoLot = new OrderPoLot { OrderLotId = lotId },
            OrderParts = [new OrderParts { PartId = partId }]
        };
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task FinishAsync_PrintsRequestedCopiesAndUpdatesMatchingPartsOnce(int printCount)
    {
        var smts = new Mock<ISmtRepository>(MockBehavior.Strict);
        var orders = new Mock<IOrderRepository>(MockBehavior.Strict);
        var histories = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var printer = new Mock<IPrinterService>(MockBehavior.Strict);
        var printerConfig = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var lot = new OrderLot { Id = 120, LotNumber = "LOT-120" };
        var rows = new List<Smt>
        {
            new()
            {
                Id = 1, LotId = lot.Id, Lot = lot, PartBatchId = 10,
                PartBatch = new PartBatch { Id = 10, PartId = 11 }, UserId = 42, ProductSelect = "A"
            },
            new()
            {
                Id = 2, LotId = lot.Id, Lot = lot, PartBatchId = 20,
                PartBatch = new PartBatch { Id = 20, PartId = 22 }, UserId = 42,
                ProductSelect = "B", PrintStart = new DateTime(2026, 11, 18)
            }
        };
        var matching = CreateOrder(1, lot.Id, 11);
        var partial = CreateOrder(2, lot.Id, 22, OrderStatus.Partial);
        var unrelated = CreateOrder(3, lot.Id, 99);
        var otherLot = CreateOrder(4, 999, 11);
        var allOrders = new List<Order> { matching, partial, unrelated, otherLot };
        var otherLotSmt = new Smt
        {
            LotId = 999, Lot = new OrderLot { Id = 999, LotNumber = "OTHER" },
            PartBatchId = 10, UserId = 42, ProductSelect = string.Empty
        };
        smts.Setup(repo => repo.GetAllAsync(
                It.Is<Expression<Func<Smt, bool>>>(predicate =>
                    predicate.Compile()(rows[0]) && !predicate.Compile()(otherLotSmt)),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(), "Lot,PartBatch", true))
            .ReturnsAsync(rows);
        smts.Setup(repo => repo.UpdateAsync(It.IsAny<Smt>())).ReturnsAsync((Smt row) => row);
        orders.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(), "", true))
            .ReturnsAsync((Expression<Func<Order, bool>> predicate,
                Func<IQueryable<Order>, IOrderedQueryable<Order>> orderBy, string includes, bool tracking) =>
                allOrders.Where(predicate.Compile()).ToList());
        orders.Setup(repo => repo.UpdateAsync(matching)).ReturnsAsync(matching);
        printerConfig.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<DomainPrinterConfig, bool>>>(), ""))
            .ReturnsAsync(new DomainPrinterConfig { AreaId = 3, IP = "127.0.0.1" });
        printer.Setup(service => service.PrintSmtFinishAsync(
                It.Is<PrintSmtFinish>(label => label.LotNumber == lot.LotNumber &&
                    label.IP == "127.0.0.1" && label.Model == "MODEL-A" && label.Customer == "CUSTOMER-A"),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = Assert.Single(await CreateService(smts, orders, histories, printer, printerConfig)
            .FinishAsync(new SmtFinishDto
            {
                LotNumber = lot.LotNumber, Model = "MODEL-A", Customer = "CUSTOMER-A", PrintCount = printCount
            }));

        Assert.Equal(lot.Id, result.LotId);
        Assert.Equal(lot.LotNumber, result.LotNumber);
        Assert.NotNull(rows[0].PrintStart);
        Assert.NotNull(rows[1].PrintEnd);
        Assert.Equal(OrderStatus.SmtCompleted, matching.Status);
        Assert.Equal(OrderStatus.Partial, partial.Status);
        Assert.Equal(OrderStatus.Created, unrelated.Status);
        Assert.Equal(OrderStatus.Created, otherLot.Status);
        smts.Verify(repo => repo.UpdateAsync(It.IsAny<Smt>()), Times.Exactly(2));
        orders.Verify(repo => repo.UpdateAsync(It.IsAny<Order>()), Times.Once);
        histories.VerifyNoOtherCalls();
        printer.Verify(service => service.PrintSmtFinishAsync(
            It.IsAny<PrintSmtFinish>(), It.IsAny<CancellationToken>()), Times.Exactly(printCount));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task FinishAsync_RejectsNonPositivePrintCountBeforeChangingRecords(int printCount)
    {
        var smts = new Mock<ISmtRepository>(MockBehavior.Strict);
        var service = CreateService(smts);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => service.FinishAsync(
            new SmtFinishDto { LotNumber = "LOT-1", PrintCount = printCount }));

        Assert.Equal("PrintCount must be greater than zero.", exception.Message);
        smts.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetByAsync_SearchesDirectLotAndReturnsLotIdInsteadOfOrderId()
    {
        var repository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var row = new Smt
        {
            Id = 1, LotId = 120, Lot = new OrderLot { Id = 120, LotNumber = "LOT-120" },
            PartBatchId = 10, UserId = 42, ProductSelect = "PRODUCT"
        };
        var other = new Smt
        {
            LotId = 999, Lot = new OrderLot { Id = 999, LotNumber = "OTHER" },
            PartBatchId = 10, UserId = 42, ProductSelect = string.Empty
        };
        repository.Setup(repo => repo.GetPagedAsync(
                1, 20,
                It.Is<Expression<Func<Smt, bool>>>(predicate =>
                    predicate.Compile()(row) && !predicate.Compile()(other)),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(), "Lot"))
            .ReturnsAsync(new PaginatedList<Smt>([row], 1, 20, 1, 1));

        var result = await CreateService(repository).GetByAsync(new SmtFilter { Search = "LOT-120", Page = 1, Limit = 20 });

        var item = Assert.Single(result.Items);
        Assert.Equal(120, item.LotId);
        Assert.Equal("LOT-120", item.LotNumber);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(item, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.Equal(120, json.RootElement.GetProperty("lotId").GetInt32());
        Assert.False(json.RootElement.TryGetProperty("orderId", out _));
    }

    [Fact]
    public void Model_SmtHasRequiredRestrictiveLotForeignKeyAndNoOrderForeignKey()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new AppDbContext(options);
        var entity = context.Model.FindEntityType(typeof(Smt))!;
        var foreignKey = Assert.Single(entity.GetForeignKeys(), key =>
            key.Properties.Any(property => property.Name == nameof(Smt.LotId)));

        Assert.Equal(typeof(OrderLot), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
        Assert.True(foreignKey.IsRequired);
        Assert.Null(entity.FindProperty("OrderId"));
    }

    [Fact]
    public void Migration_BackfillsActualLotIdsBeforeDroppingOrderIds()
    {
        var operations = new ReplaceSmtOrderWithLot().UpOperations.ToList();
        var add = operations.FindIndex(operation => operation is AddColumnOperation column && column.Name == "LotId");
        var backfill = operations.FindIndex(operation => operation is SqlOperation sql &&
            sql.Sql.Contains("SET smt.LotId = reference.OrderLotId"));
        var required = operations.FindIndex(operation => operation is AlterColumnOperation column &&
            column.Name == "LotId" && !column.IsNullable);
        var drop = operations.FindIndex(operation => operation is DropColumnOperation column && column.Name == "OrderId");

        Assert.True(add >= 0);
        Assert.True(backfill > add);
        Assert.True(required > backfill);
        Assert.True(drop > required);
        Assert.Contains(operations.OfType<SqlOperation>(), sql =>
            sql.Sql.Contains("orders.Id = smt.OrderId") && sql.Sql.Contains("orders.OrderPoLotId"));
        Assert.DoesNotContain(operations, operation => operation is RenameColumnOperation);
    }

    [Fact]
    public void Migration_RollbackRejectsMissingOrAmbiguousOrderAssignmentsBeforeChangingSchema()
    {
        var operations = new ReplaceSmtOrderWithLot().DownOperations.ToList();
        var add = operations.FindIndex(operation => operation is AddColumnOperation);
        var guards = operations.Take(add).OfType<SqlOperation>()
            .Where(sql => sql.Sql.Contains("INSERT INTO smt_order_rollback_validation")).ToList();

        Assert.Equal(2, guards.Count);
        Assert.All(guards, sql =>
        {
            Assert.Contains("COUNT(DISTINCT orders.Id)", sql.Sql);
            Assert.Contains("COALESCE(matches.OrderCount, 0) <> 1", sql.Sql);
        });
    }
}
