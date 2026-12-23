using System.Linq.Expressions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.SmtTests;

public class SmtServiceTests
{
    private static ICurrentUserService CurrentUserService =>
        Mock.Of<ICurrentUserService>(service => service.UserId == 42);

    private static OrderPoLot CreateOrderPoLot(int id, string lotNumber)
    {
        return new OrderPoLot
        {
            Id = id,
            OrderPOId = id,
            OrderPO = new OrderPO { Id = id, PONumber = $"PO-{id}" },
            OrderLotId = id,
            OrderLot = new OrderLot { Id = id, LotNumber = lotNumber }
        };
    }

    [Fact]
    public async Task AcceptanceAsync_WhenLatestHistoryIsWarehouse2StockOut_CreatesAcceptanceHistory()
    {
        var partBatchRepository = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);

        partBatchRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new PartBatch { Id = 1, StkNumber = "STK-001" });

        partHistoryService
            .Setup(service => service.GetLatestByStkNumberAsync("STK-001"))
            .ReturnsAsync(new PartHistoryDto
            {
                PartBatchId = 1,
                AreaId = 2,
                AreaName = "Warehouse 2",
                Action = nameof(PartBatchHistoryAction.StockOut)
            });

        partHistoryService
            .Setup(service => service.CreatePartHistory(It.Is<PartHistoryCreateDto>(history =>
                history.StkNumber == "STK-001" &&
                history.AreaId == 3 &&
                history.Action == PartBatchHistoryAction.Acceptance)))
            .ReturnsAsync(new PartHistoryDto
            {
                Id = 2,
                PartBatchId = 1,
                AreaId = 3,
                AreaName = "SMT",
                Action = nameof(PartBatchHistoryAction.Acceptance)
            });

        var service = new SmtService(
            new Mock<ISmtRepository>(MockBehavior.Strict).Object,
            new Mock<IOrderRepository>(MockBehavior.Strict).Object,
            partBatchRepository.Object,
            partHistoryService.Object,
            new Mock<IPrinterService>(MockBehavior.Strict).Object,
            new Mock<IPrinterConfigRepository>(MockBehavior.Strict).Object,
            CurrentUserService,
            NullLogger<SmtService>.Instance);

        var result = await service.AcceptanceAsync(new SmtAcceptanceDto
        {
            StkNumber = " STK-001 "
        });

        Assert.Equal(3, result.AreaId);
        Assert.Equal(nameof(PartBatchHistoryAction.Acceptance), result.Action);
        partHistoryService.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenStkIsAssignedToLot_DoesNotValidateLatestArea()
    {
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var orderRepository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var partBatchRepository = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var batch = new PartBatch { Id = 1, PartId = 11, StkNumber = "STK-001" };
        var otherLotSmt = new Smt
        {
            Id = 1,
            LotId = 2,
            PartBatchId = batch.Id,
            ProductSelect = string.Empty,
            UserId = 42,
            Lot = new OrderLot { Id = 2, LotNumber = "LOT-OTHER" }
        };
        var targetOrder = new Order
        {
            Id = 10,
            Status = OrderStatus.Created,
            OrderPoLotId = 1,
            OrderPoLot = CreateOrderPoLot(1, "LOT-1"),
            OrderLotProduct = new OrderLotProduct
            {
                ProductId = 10,
                Product = new Product
                {
                    Id = 10,
                    ProductParts =
                    [
                        new ProductPart { Id = 55, ProductId = 10, PartId = 11, JetNumber = 12, LineId = 3, MachineId = 4 }
                    ]
                }
            },
            OrderParts =
            [
                new OrderParts
                {
                    Id = 1,
                    OrderId = 10,
                    PartId = 11,
                    LineId = 3,
                    MachineId = 4,
                    OrderPartStks =
                    [
                        new OrderPartStk { Id = 1, PartBatchId = batch.Id }
                    ]
                }
            ]
        };

        smtRepository
            .Setup(repository => repository.GetAllAsync(
                It.Is<Expression<Func<Smt, bool>>>(predicate =>
                    !predicate.Compile()(otherLotSmt)),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync([]);
        partBatchRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync([batch]);
        orderRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                It.IsAny<string>(),
                true))
            .ReturnsAsync([targetOrder]);
        smtRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Smt>()))
            .ReturnsAsync((Smt smt) => smt);
        partHistoryService
            .Setup(service => service.CreatePartHistory(It.Is<PartHistoryCreateDto>(history =>
                history.StkNumber == batch.StkNumber &&
                history.AreaId == 3 &&
                history.Action == PartBatchHistoryAction.Register)))
            .ReturnsAsync(new PartHistoryDto());
        orderRepository
            .Setup(repository => repository.UpdateAsync(targetOrder))
            .ReturnsAsync(targetOrder);

        var service = new SmtService(
            smtRepository.Object,
            orderRepository.Object,
            partBatchRepository.Object,
            partHistoryService.Object,
            new Mock<IPrinterService>(MockBehavior.Strict).Object,
            new Mock<IPrinterConfigRepository>(MockBehavior.Strict).Object,
            CurrentUserService,
            NullLogger<SmtService>.Instance);

        var result = await service.CreateAsync(new SmtRegisterDto
        {
            LotNumber = "LOT-1",
            ProductId = 10,
            Items = [new() { PartBatchId = batch.Id, ProductPartId = 55 }]
        });

        var response = Assert.Single(result);
        Assert.Equal(42, response.UserId);
        smtRepository.Verify(repository => repository.AddAsync(
            It.Is<Smt>(smt => smt.UserId == 42)), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenStkIsAlreadyRegisteredForSameLot_Throws()
    {
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var existingSmt = new Smt
        {
            Id = 1,
            LotId = 1,
            PartBatchId = 1,
            ProductSelect = string.Empty,
            UserId = 42,
            Lot = new OrderLot { Id = 1, LotNumber = "LOT-1" }
        };

        smtRepository
            .Setup(repository => repository.GetAllAsync(
                It.Is<Expression<Func<Smt, bool>>>(predicate =>
                    predicate.Compile()(existingSmt)),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync([existingSmt]);

        var service = new SmtService(
            smtRepository.Object,
            new Mock<IOrderRepository>(MockBehavior.Strict).Object,
            new Mock<IPartBatchRepository>(MockBehavior.Strict).Object,
            new Mock<IPartHistoryService>(MockBehavior.Strict).Object,
            new Mock<IPrinterService>(MockBehavior.Strict).Object,
            new Mock<IPrinterConfigRepository>(MockBehavior.Strict).Object,
            CurrentUserService,
            NullLogger<SmtService>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new SmtRegisterDto
            {
                LotNumber = "LOT-1",
                ProductId = 10,
                Items = [new() { PartBatchId = 1, ProductPartId = 55 }]
            }));

        smtRepository.Verify(repository => repository.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 2)]
    public async Task FinishAsync_WhenPrintingFails_StopsAndThrows(int printCount, int failOnCopy)
    {
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var orderRepository = new Mock<IOrderRepository>(MockBehavior.Strict);
        orderRepository.Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                It.IsAny<string>(), true))
            .ReturnsAsync([]);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var printerService = new Mock<IPrinterService>(MockBehavior.Strict);
        var printerConfigRepository = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var smt = new Smt
        {
            Id = 1,
            LotId = 30,
            PartBatchId = 20,
            ProductSelect = string.Empty,
            UserId = 42,
            Lot = new OrderLot { Id = 30, LotNumber = "LOT-1" },
            PartBatch = new PartBatch { Id = 20, StkNumber = "STK-001" }
        };

        smtRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Smt, bool>>>(),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                It.IsAny<string>(),
                true))
            .ReturnsAsync([smt]);
        smtRepository
            .Setup(repository => repository.UpdateAsync(smt))
            .ReturnsAsync(smt);
        printerConfigRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig
            {
                Id = 1,
                AreaId = 3,
                IP = "127.0.0.1"
            });
        var printAttempts = 0;
        printerService
            .Setup(service => service.PrintSmtFinishAsync(
                It.IsAny<PrintSmtFinish>(),
                It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                printAttempts++;
                return printAttempts == failOnCopy
                    ? Task.FromException(new InvalidOperationException("Printer unavailable"))
                    : Task.CompletedTask;
            });

        var service = new SmtService(
            smtRepository.Object,
            orderRepository.Object,
            new Mock<IPartBatchRepository>(MockBehavior.Strict).Object,
            partHistoryService.Object,
            printerService.Object,
            printerConfigRepository.Object,
            CurrentUserService,
            NullLogger<SmtService>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.FinishAsync(new SmtFinishDto { LotNumber = "LOT-1", PrintCount = printCount }));

        Assert.Equal("Printer unavailable", exception.Message);
        printerService.Verify(service => service.PrintSmtFinishAsync(
            It.IsAny<PrintSmtFinish>(), It.IsAny<CancellationToken>()), Times.Exactly(failOnCopy));
        smtRepository.Verify(repository => repository.UpdateAsync(smt), Times.Once);
        partHistoryService.Verify(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()), Times.Never);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task FinishAsync_DoesNotCreateSmtHistory(
        int latestAreaId)
    {
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var orderRepository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var printerService = new Mock<IPrinterService>(MockBehavior.Strict);
        var printerConfigRepository = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var order = new Order
        {
            Id = 10,
            Status = OrderStatus.SmtRegister,
            OrderPoLotId = 30,
            OrderPoLot = CreateOrderPoLot(30, "LOT-1"),
            OrderParts = [new OrderParts { PartId = 11 }]
        };
        orderRepository.Setup(repository => repository.GetAllAsync(
                It.Is<Expression<Func<Order, bool>>>(predicate => predicate.Compile()(order)),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                It.IsAny<string>(), true))
            .ReturnsAsync([order]);
        var smt = new Smt
        {
            Id = 1,
            LotId = order.OrderPoLot.OrderLotId,
            Lot = order.OrderPoLot.OrderLot,
            PartBatchId = 20,
            ProductSelect = string.Empty,
            UserId = 42,
            PartBatch = new PartBatch
            {
                Id = 20,
                PartId = 11,
                StkNumber = "STK-001",
                PartHistories =
                [
                    new PartHistory
                    {
                        Id = 10,
                        AreaId = latestAreaId,
                        Action = latestAreaId == 5
                            ? PartBatchHistoryAction.Delivered
                            : PartBatchHistoryAction.Register
                    }
                ]
            }
        };

        smtRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Smt, bool>>>(),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                "Lot,PartBatch",
                true))
            .ReturnsAsync([smt]);
        smtRepository
            .Setup(repository => repository.UpdateAsync(smt))
            .ReturnsAsync(smt);
        printerConfigRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new ShinseiTraceabilitySystemApi.Domain.Entites.PrinterConfig
            {
                Id = 1,
                AreaId = 3,
                IP = "127.0.0.1"
            });
        printerService
            .Setup(service => service.PrintSmtFinishAsync(
                It.IsAny<PrintSmtFinish>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        orderRepository
            .Setup(repository => repository.UpdateAsync(order))
            .ReturnsAsync(order);

        var service = new SmtService(
            smtRepository.Object,
            orderRepository.Object,
            new Mock<IPartBatchRepository>(MockBehavior.Strict).Object,
            partHistoryService.Object,
            printerService.Object,
            printerConfigRepository.Object,
            CurrentUserService,
            NullLogger<SmtService>.Instance);

        var response = Assert.Single(await service.FinishAsync(new SmtFinishDto { LotNumber = "LOT-1" }));

        Assert.Equal(30, response.LotId);
        Assert.Equal(OrderStatus.SmtCompleted, order.Status);
        Assert.NotNull(smt.PrintStart);
        printerService.Verify(service => service.PrintSmtFinishAsync(
            It.IsAny<PrintSmtFinish>(), It.IsAny<CancellationToken>()), Times.Once);
        partHistoryService.Verify(
            history => history.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()),
            Times.Never);
    }
}
