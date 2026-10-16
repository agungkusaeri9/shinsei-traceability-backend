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
            NullLogger<SmtService>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.FinishAsync(new SmtFinishDto { LotNumber = "LOT-1" }));

        Assert.Equal("Printer unavailable", exception.Message);
    }
}
