using System.Linq.Expressions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.AssyTests;

public class AssyAcceptanceServiceTests
{
    [Fact]
    public async Task CreateAsync_WhenDtoStkIsNotAcceptedByAssembly_Throws()
    {
        var assyRepository = new Mock<IGenericRepository<Assy>>(MockBehavior.Strict);
        var orderLotRepository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var partBatchRepository = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);

        orderLotRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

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
                AreaId = 3,
                AreaName = "SMT",
                Action = nameof(PartBatchHistoryAction.Acceptance)
            });

        var service = new AssyService(
            assyRepository.Object,
            new Mock<IGenericRepository<AssyBox>>(MockBehavior.Strict).Object,
            orderLotRepository.Object,
            new Mock<IGenericRepository<Box>>(MockBehavior.Strict).Object,
            partBatchRepository.Object,
            smtRepository.Object,
            new Mock<ICurrentUserService>(MockBehavior.Strict).Object,
            partHistoryService.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new AssyCreateDto
            {
                LotNumber = "LOT-1",
                Stks = ["STK-001"]
            }));

        Assert.Contains("STK-001", exception.Message);
        assyRepository.Verify(repository => repository.AddAsync(It.IsAny<Assy>()), Times.Never);
    }

    [Theory]
    [InlineData(PartBatchHistoryAction.Register)]
    [InlineData(PartBatchHistoryAction.Finish)]
    [InlineData(PartBatchHistoryAction.Delivered)]
    public async Task CreateAsync_WhenSmtBatchAlreadyProcessed_DoesNotRegisterItAgain(
        PartBatchHistoryAction latestAction)
    {
        var assyRepository = new Mock<IGenericRepository<Assy>>(MockBehavior.Strict);
        var orderLotRepository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var currentUserService = new Mock<ICurrentUserService>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var deliveredBatch = new PartBatch
        {
            Id = 1,
            StkNumber = "STK-001",
            PartHistories =
            [
                new PartHistory
                {
                    Id = 10,
                    AreaId = latestAction == PartBatchHistoryAction.Delivered ? 5 : 4,
                    Action = latestAction
                }
            ]
        };

        orderLotRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });
        smtRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Smt, bool>>>(),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                It.Is<string>(includes => includes.Contains("PartBatch.PartHistories")),
                It.IsAny<bool>()))
            .ReturnsAsync([
                new Smt
                {
                    Id = 1,
                    OrderId = 1,
                    PartBatchId = deliveredBatch.Id,
                    UserId = 42,
                    PartBatch = deliveredBatch,
                    ProductSelect = string.Empty
                }
            ]);
        assyRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<Assy, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new Assy { Id = 1, LotId = 1, PartBatchId = null, UserId = 42 });
        currentUserService.Setup(service => service.UserId).Returns(42);

        var service = new AssyService(
            assyRepository.Object,
            new Mock<IGenericRepository<AssyBox>>(MockBehavior.Strict).Object,
            orderLotRepository.Object,
            new Mock<IGenericRepository<Box>>(MockBehavior.Strict).Object,
            new Mock<IPartBatchRepository>(MockBehavior.Strict).Object,
            smtRepository.Object,
            currentUserService.Object,
            partHistoryService.Object);

        var result = await service.CreateAsync(new AssyCreateDto
        {
            LotNumber = "LOT-1",
            Stks = []
        });

        Assert.Empty(result.Parts);
        partHistoryService.Verify(
            history => history.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenOnlyLotNumber_DoesNotDuplicateLotAssyRecord()
    {
        var assyRepository = new Mock<IGenericRepository<Assy>>(MockBehavior.Strict);
        var orderLotRepository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var currentUserService = new Mock<ICurrentUserService>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var existingAssy = new Assy
        {
            Id = 1,
            LotId = 1,
            PartBatchId = null,
            UserId = 42,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var registeredBatch = new PartBatch
        {
            Id = 1,
            StkNumber = "STK-001",
            PartHistories =
            [
                new PartHistory
                {
                    Id = 1,
                    AreaId = 4,
                    Action = PartBatchHistoryAction.Register
                }
            ]
        };

        orderLotRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });
        smtRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Smt, bool>>>(),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync([
                new Smt
                {
                    Id = 1,
                    OrderId = 1,
                    PartBatchId = registeredBatch.Id,
                    UserId = 42,
                    PartBatch = registeredBatch,
                    ProductSelect = string.Empty
                }
            ]);
        assyRepository
            .SetupSequence(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<Assy, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync((Assy?)null)
            .ReturnsAsync(existingAssy);
        assyRepository
            .Setup(repository => repository.AddAsync(It.Is<Assy>(assy =>
                assy.LotId == 1 && !assy.PartBatchId.HasValue)))
            .ReturnsAsync(existingAssy);
        currentUserService.Setup(service => service.UserId).Returns(42);

        var service = new AssyService(
            assyRepository.Object,
            new Mock<IGenericRepository<AssyBox>>(MockBehavior.Strict).Object,
            orderLotRepository.Object,
            new Mock<IGenericRepository<Box>>(MockBehavior.Strict).Object,
            new Mock<IPartBatchRepository>(MockBehavior.Strict).Object,
            smtRepository.Object,
            currentUserService.Object,
            partHistoryService.Object);
        var dto = new AssyCreateDto { LotNumber = "LOT-1", Stks = [] };

        var firstResult = await service.CreateAsync(dto);
        var secondResult = await service.CreateAsync(dto);

        Assert.Equal(existingAssy.CreatedAt, firstResult.CreatedAt);
        Assert.Equal(existingAssy.CreatedAt, secondResult.CreatedAt);
        assyRepository.Verify(repository => repository.AddAsync(It.IsAny<Assy>()), Times.Once);
        partHistoryService.Verify(
            history => history.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()),
            Times.Never);
    }

    [Fact]
    public async Task FinishAsync_WhenBatchIsDelivered_DoesNotCreateAnotherHistory()
    {
        var assyRepository = new Mock<IGenericRepository<Assy>>(MockBehavior.Strict);
        var assyBoxRepository = new Mock<IGenericRepository<AssyBox>>(MockBehavior.Strict);
        var orderLotRepository = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        var boxRepository = new Mock<IGenericRepository<Box>>(MockBehavior.Strict);
        var smtRepository = new Mock<ISmtRepository>(MockBehavior.Strict);
        var currentUserService = new Mock<ICurrentUserService>(MockBehavior.Strict);
        var partHistoryService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var deliveredBatch = new PartBatch
        {
            Id = 1,
            StkNumber = "STK-001",
            PartHistories =
            [
                new PartHistory
                {
                    Id = 10,
                    AreaId = 5,
                    Action = PartBatchHistoryAction.Delivered
                }
            ]
        };

        orderLotRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<OrderLot, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });
        boxRepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<Box, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(new Box { Id = 1, Name = "BOX-1", Used = false });
        assyBoxRepository
            .Setup(repository => repository.AddAsync(It.IsAny<AssyBox>()))
            .ReturnsAsync(new AssyBox { Id = 1, LotId = 1, BoxId = 1, UserId = 42 });
        boxRepository
            .Setup(repository => repository.UpdateAsync(It.IsAny<Box>()))
            .ReturnsAsync((Box box) => box);
        smtRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Smt, bool>>>(),
                It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
                It.Is<string>(includes => includes.Contains("PartBatch.PartHistories")),
                It.IsAny<bool>()))
            .ReturnsAsync([
                new Smt
                {
                    Id = 1,
                    OrderId = 1,
                    PartBatchId = deliveredBatch.Id,
                    UserId = 42,
                    PartBatch = deliveredBatch,
                    ProductSelect = string.Empty
                }
            ]);
        assyRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Assy, bool>>>(),
                It.IsAny<Func<IQueryable<Assy>, IOrderedQueryable<Assy>>>(),
                It.Is<string>(includes => includes.Contains("PartBatch.PartHistories")),
                It.IsAny<bool>()))
            .ReturnsAsync([]);
        currentUserService.Setup(service => service.UserId).Returns(42);

        var service = new AssyService(
            assyRepository.Object,
            assyBoxRepository.Object,
            orderLotRepository.Object,
            boxRepository.Object,
            new Mock<IPartBatchRepository>(MockBehavior.Strict).Object,
            smtRepository.Object,
            currentUserService.Object,
            partHistoryService.Object);

        await service.FinishAsync(new AssyBoxCreateDto
        {
            LotNumber = "LOT-1",
            BoxName = "BOX-1"
        });

        partHistoryService.Verify(
            history => history.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()),
            Times.Never);
    }
}
