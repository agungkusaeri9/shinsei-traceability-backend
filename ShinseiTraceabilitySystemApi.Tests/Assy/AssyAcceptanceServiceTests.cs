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
}
