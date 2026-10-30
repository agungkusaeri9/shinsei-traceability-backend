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
    public async Task CreateAsync_WhenLatestHistoryIsNotSmtAcceptance_Throws()
    {
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var partBatchRepository = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);

        smtRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Smt, bool>>>(),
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
            .ReturnsAsync([new PartBatch { Id = 1, StkNumber = "STK-001" }]);

        partHistoryService
            .Setup(service => service.GetLatestByStkNumberAsync("STK-001"))
            .ReturnsAsync(new PartHistoryDto
            {
                PartBatchId = 1,
                AreaId = 2,
                AreaName = "Warehouse 2",
                Action = nameof(PartBatchHistoryAction.StockOut)
            });

        var service = new SmtService(
            smtRepository.Object,
            new Mock<IOrderRepository>(MockBehavior.Strict).Object,
            partBatchRepository.Object,
            partHistoryService.Object,
            new Mock<IPrinterService>(MockBehavior.Strict).Object,
            new Mock<IPrinterConfigRepository>(MockBehavior.Strict).Object,
            CurrentUserService,
            NullLogger<SmtService>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new SmtRegisterDto
            {
                LotNumber = "LOT-1",
                PartBatchIds = [1]
            }));

        Assert.Contains("STK-001", exception.Message);
        smtRepository.Verify(repository => repository.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Theory]
    [InlineData(PartBatchHistoryAction.Register)]
    [InlineData(PartBatchHistoryAction.Finish)]
    public async Task CreateAsync_WhenStkIsAlreadyUsedByAnotherLotAndStillInSmt_AllowsRegistration(
        PartBatchHistoryAction latestAction)
    {
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var orderRepository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var partBatchRepository = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var batch = new PartBatch { Id = 1, StkNumber = "STK-001" };
        var otherLotSmt = new Smt
        {
            Id = 1,
            OrderId = 20,
            PartBatchId = batch.Id,
            ProductSelect = string.Empty,
            UserId = 42,
            Order = new Order
            {
                Id = 20,
                OrderLot = new OrderLot { Id = 2, LotNumber = "LOT-OTHER" }
            }
        };
        var targetOrder = new Order
        {
            Id = 10,
            Status = OrderStatus.Created,
            OrderLot = new OrderLot { Id = 1, LotNumber = "LOT-1" },
            OrderParts =
            [
                new OrderParts
                {
                    Id = 1,
                    OrderId = 10,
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
        partHistoryService
            .Setup(service => service.GetLatestByStkNumberAsync(batch.StkNumber))
            .ReturnsAsync(new PartHistoryDto
            {
                PartBatchId = batch.Id,
                AreaId = 3,
                AreaName = "SMT",
                Action = latestAction.ToString()
            });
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
            PartBatchIds = [batch.Id]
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
            OrderId = 10,
            PartBatchId = 1,
            ProductSelect = string.Empty,
            UserId = 42,
            Order = new Order
            {
                Id = 10,
                OrderLot = new OrderLot { Id = 1, LotNumber = "LOT-1" }
            }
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
                PartBatchIds = [1]
            }));

        smtRepository.Verify(repository => repository.AddAsync(It.IsAny<Smt>()), Times.Never);
    }

    [Fact]
    public async Task FinishAsync_WhenPrintingFails_Throws()
    {
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var printerService = new Mock<IPrinterService>(MockBehavior.Strict);
        var printerConfigRepository = new Mock<IPrinterConfigRepository>(MockBehavior.Strict);
        var smt = new Smt
        {
            Id = 1,
            OrderId = 10,
            PartBatchId = 20,
            ProductSelect = string.Empty,
            UserId = 42,
            Order = new Order
            {
                Id = 10,
                OrderLot = new OrderLot { Id = 30, LotNumber = "LOT-1" }
            },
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
        partHistoryService
            .Setup(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .ReturnsAsync(new PartHistoryDto());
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
            .ThrowsAsync(new InvalidOperationException("Printer unavailable"));

        var service = new SmtService(
            smtRepository.Object,
            new Mock<IOrderRepository>(MockBehavior.Strict).Object,
            new Mock<IPartBatchRepository>(MockBehavior.Strict).Object,
            partHistoryService.Object,
            printerService.Object,
            printerConfigRepository.Object,
            CurrentUserService,
            NullLogger<SmtService>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.FinishAsync(new SmtFinishDto { LotNumber = "LOT-1" }));

        Assert.Equal("Printer unavailable", exception.Message);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public async Task FinishAsync_WhenBatchIsAlreadyDownstream_DoesNotCreateSmtHistory(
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
            OrderLot = new OrderLot { Id = 30, LotNumber = "LOT-1" }
        };
        var smt = new Smt
        {
            Id = 1,
            OrderId = order.Id,
            Order = order,
            PartBatchId = 20,
            ProductSelect = string.Empty,
            UserId = 42,
            PartBatch = new PartBatch
            {
                Id = 20,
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
                It.Is<string>(includes => includes.Contains("PartBatch.PartHistories")),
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

        await service.FinishAsync(new SmtFinishDto { LotNumber = "LOT-1" });

        partHistoryService.Verify(
            history => history.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()),
            Times.Never);
    }
}
