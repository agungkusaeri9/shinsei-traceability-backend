using System.Linq.Expressions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Extentions;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using DomainEntites = ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Tests.AssyTests;

public class AssyServiceTests
{
    private readonly Mock<IGenericRepository<Assy>> _assyRepositoryMock;
    private readonly Mock<IGenericRepository<AssyBox>> _assyBoxRepositoryMock;
    private readonly Mock<IGenericRepository<OrderLot>> _orderLotRepositoryMock;
    private readonly Mock<IGenericRepository<DomainEntites.Box>> _boxRepositoryMock;
    private readonly Mock<IPartBatchRepository> _partBatchRepositoryMock;
    private readonly Mock<ISmtRepository> _smtRepositoryMock;
    private readonly Mock<ICurrentUserService> _currentUserServiceMock;
    private readonly Mock<IPartHistoryService> _partHistoryServiceMock;
    private readonly AssyService _sut;

    public AssyServiceTests()
    {
        _assyRepositoryMock = new Mock<IGenericRepository<Assy>>(MockBehavior.Strict);
        _assyBoxRepositoryMock = new Mock<IGenericRepository<AssyBox>>(MockBehavior.Strict);
        _orderLotRepositoryMock = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        _boxRepositoryMock = new Mock<IGenericRepository<DomainEntites.Box>>(MockBehavior.Strict);
        _partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        _smtRepositoryMock = new Mock<ISmtRepository>(MockBehavior.Strict);
        _currentUserServiceMock = new Mock<ICurrentUserService>(MockBehavior.Strict);
        _partHistoryServiceMock = new Mock<IPartHistoryService>(MockBehavior.Strict);

        _currentUserServiceMock.Setup(u => u.UserId).Returns(42);

        _smtRepositoryMock.Setup(r => r.GetAllAsync(
            It.IsAny<Expression<Func<Smt, bool>>>(),
            It.IsAny<Func<IQueryable<Smt>, IOrderedQueryable<Smt>>>(),
            It.IsAny<string>(),
            It.IsAny<bool>())).ReturnsAsync([]);
        _assyRepositoryMock.Setup(r => r.GetAllAsync(
            It.IsAny<Expression<Func<Assy, bool>>>(),
            It.IsAny<Func<IQueryable<Assy>, IOrderedQueryable<Assy>>>(),
            It.IsAny<string>(),
            It.IsAny<bool>())).ReturnsAsync([]);
        _partHistoryServiceMock.Setup(r => r.GetLatestByStkNumberAsync(It.IsAny<string>()))
            .ReturnsAsync(new PartHistoryDto { AreaId = 4, Action = nameof(PartBatchHistoryAction.Acceptance) });
        _partHistoryServiceMock.Setup(r => r.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .ReturnsAsync(new PartHistoryDto());

        _sut = new AssyService(
            _assyRepositoryMock.Object,
            _assyBoxRepositoryMock.Object,
            _orderLotRepositoryMock.Object,
            _boxRepositoryMock.Object,
            _partBatchRepositoryMock.Object,
            _smtRepositoryMock.Object,
            _currentUserServiceMock.Object,
            _partHistoryServiceMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ReturnsAssyDtoWithParts()
    {
        var dto = new AssyCreateDto { LotNumber = "LOT-1", Stks = new List<string> { "STK001", "STK002" } };

        var orderLot = new OrderLot { Id = 1, LotNumber = "LOT-1" };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(orderLot);

        _partBatchRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(new List<PartBatch>
            {
                new() { Id = 10, PartId = 101, StkNumber = "STK001" },
                new() { Id = 20, PartId = 202, StkNumber = "STK002" }
            });

        _assyRepositoryMock
            .SetupSequence(r => r.AddAsync(It.IsAny<Assy>()))
            .ReturnsAsync(new Assy { Id = 100, LotId = 1, PartBatchId = 10, UserId = 42, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow })
            .ReturnsAsync(new Assy { Id = 101, LotId = 1, PartBatchId = 20, UserId = 42, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });

        var result = await _sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal("LOT-1", result.LotNumber);
        Assert.Equal(42, result.UserId);
        Assert.Equal(2, result.Parts.Count);
        Assert.Equal(10, result.Parts[0].PartBatchId);
        Assert.Equal("STK001", result.Parts[0].StkNumber);
        Assert.Equal(20, result.Parts[1].PartBatchId);
        Assert.Equal("STK002", result.Parts[1].StkNumber);
        _assyRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Assy>()), Times.Exactly(2));
    }

    [Fact]
    public async Task CreateAsync_WhenStksEmptyAndNoSmtBatches_ThrowsKeyNotFound()
    {
        var dto = new AssyCreateDto { LotNumber = "LOT-1", Stks = new List<string>() };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        _assyRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Assy>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenStksNullAndNoSmtBatches_ThrowsKeyNotFound()
    {
        var dto = new AssyCreateDto { LotNumber = "LOT-1", Stks = null };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        _assyRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Assy>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenLotNotFound_ThrowsKeyNotFound()
    {
        var dto = new AssyCreateDto { LotNumber = "MISSING", Stks = new List<string> { "STK001" } };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((OrderLot?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        Assert.Contains("OrderLot with LotNumber", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenStkNotFound_ThrowsKeyNotFound()
    {
        var dto = new AssyCreateDto { LotNumber = "LOT-1", Stks = new List<string> { "STK001", "STK_MISSING" } };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        _partBatchRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(new List<PartBatch>
            {
                new() { Id = 10, StkNumber = "STK001" }
            });

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        Assert.Contains("STK_MISSING", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateStks_Deduplicates()
    {
        var dto = new AssyCreateDto { LotNumber = "LOT-1", Stks = new List<string> { "STK001", "STK001" } };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        _partBatchRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(new List<PartBatch>
            {
                new() { Id = 10, StkNumber = "STK001" }
            });

        _assyRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Assy>()))
            .ReturnsAsync(new Assy { Id = 100, LotId = 1, PartBatchId = 10, UserId = 42, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });

        var result = await _sut.CreateAsync(dto);

        Assert.Single(result.Parts);
        Assert.Equal("STK001", result.Parts[0].StkNumber);
        _assyRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Assy>()), Times.Once);
    }

    // --- FinishAsync tests ---

    [Fact]
    public async Task FinishAsync_WhenBoxNotUsed_CreatesAndReturnsDto()
    {
        var dto = new AssyBoxCreateDto { LotNumber = "LOT-1", BoxName = "BOX-A" };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        _boxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new DomainEntites.Box { Id = 5, Name = "BOX-A", Used = false });

        _assyBoxRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<AssyBox>()))
            .ReturnsAsync(new AssyBox { Id = 200, LotId = 1, BoxId = 5, UserId = 42, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });

        _boxRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<DomainEntites.Box>()))
            .ReturnsAsync((DomainEntites.Box b) => b);

        var result = await _sut.FinishAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(200, result.Id);
        Assert.Equal(1, result.LotId);
        Assert.Equal("LOT-1", result.LotNumber);
        Assert.Single(result.Boxes);
        Assert.Equal(5, result.Boxes[0].BoxId);
        Assert.Equal("BOX-A", result.Boxes[0].BoxName);
        Assert.Equal(42, result.UserId);
        _assyBoxRepositoryMock.Verify(r => r.AddAsync(It.IsAny<AssyBox>()), Times.Once);
        _boxRepositoryMock.Verify(r => r.UpdateAsync(It.Is<DomainEntites.Box>(b => b.Used == true)), Times.Once);
    }

    [Fact]
    public async Task FinishAsync_WhenBoxUsedBySameLot_UpdatesAndReturnsDto()
    {
        var dto = new AssyBoxCreateDto { LotNumber = "LOT-1", BoxName = "BOX-A" };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        _boxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new DomainEntites.Box { Id = 5, Name = "BOX-A", Used = true });

        _assyBoxRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<AssyBox, bool>>>(),
                It.IsAny<Func<IQueryable<AssyBox>, IOrderedQueryable<AssyBox>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(new List<AssyBox>
            {
                new() { Id = 100, LotId = 1, BoxId = 5, UserId = 42, CreatedAt = DateTime.UtcNow.AddDays(-1), UpdatedAt = DateTime.UtcNow.AddDays(-1) }
            });

        _assyBoxRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<AssyBox>()))
            .ReturnsAsync((AssyBox b) => b);

        var exception = await Assert.ThrowsAsync<ConflictException>(() => _sut.FinishAsync(dto));

        Assert.Contains("already finished", exception.Message);
        _assyBoxRepositoryMock.Verify(r => r.AddAsync(It.IsAny<AssyBox>()), Times.Never);
        _assyBoxRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<AssyBox>()), Times.Never);
    }

    [Fact]
    public async Task FinishAsync_WhenLotNotFound_ThrowsKeyNotFound()
    {
        var dto = new AssyBoxCreateDto { LotNumber = "MISSING", BoxName = "BOX-A" };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((OrderLot?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.FinishAsync(dto));
        Assert.Contains("OrderLot with LotNumber", ex.Message);
    }

    [Fact]
    public async Task FinishAsync_WhenBoxNotFound_ThrowsKeyNotFound()
    {
        var dto = new AssyBoxCreateDto { LotNumber = "LOT-1", BoxName = "MISSING" };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        _boxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((DomainEntites.Box?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.FinishAsync(dto));
        Assert.Contains("Box with Name MISSING not found", ex.Message);
    }

    [Fact]
    public async Task FinishAsync_WhenBoxUsedByDifferentLot_ThrowsInvalidOperation()
    {
        var dto = new AssyBoxCreateDto { LotNumber = "LOT-1", BoxName = "BOX-A" };

        _orderLotRepositoryMock
            .SetupSequence(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" })
            .ReturnsAsync(new OrderLot { Id = 2, LotNumber = "LOT-OTHER" });

        _boxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new DomainEntites.Box { Id = 5, Name = "BOX-A", Used = true });

        _assyBoxRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<AssyBox, bool>>>(),
                It.IsAny<Func<IQueryable<AssyBox>, IOrderedQueryable<AssyBox>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(new List<AssyBox>
            {
                new() { Id = 100, LotId = 2, BoxId = 5, UserId = 99 }
            });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.FinishAsync(dto));
        Assert.Contains("Box is already used by lot LOT-OTHER", ex.Message);
    }

    // --- CreateDeliveredAsync tests ---

    [Fact]
    public async Task CreateDeliveredAsync_WhenValid_SetsDeliveredAtAndReturnsDto()
    {
        _boxRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(),
                It.IsAny<Func<IQueryable<DomainEntites.Box>, IOrderedQueryable<DomainEntites.Box>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([new DomainEntites.Box { Id = 5, Name = "BOX-A", Used = true }]);

        _assyBoxRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<AssyBox, bool>>>(),
                It.IsAny<Func<IQueryable<AssyBox>, IOrderedQueryable<AssyBox>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([new AssyBox { Id = 100, LotId = 1, BoxId = 5, UserId = 42, CreatedAt = DateTime.UtcNow.AddDays(-1), UpdatedAt = DateTime.UtcNow.AddDays(-1) }]);

        _assyBoxRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<AssyBox>()))
            .ReturnsAsync((AssyBox b) => b);

        _boxRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<DomainEntites.Box>()))
            .ReturnsAsync((DomainEntites.Box b) => b);

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        var before = DateTime.Now;
        var result = await _sut.CreateDeliveredAsync(new AssyBoxDelivered { BoxNames = ["BOX-A"] });
        var after = DateTime.Now;

        Assert.NotNull(result);
        Assert.Equal(100, result.Id);
        Assert.Single(result.Boxes);
        Assert.Equal("BOX-A", result.Boxes[0].BoxName);
        Assert.Equal("LOT-1", result.LotNumber);
        Assert.NotNull(result.DeliveredAt);
        Assert.InRange(result.DeliveredAt.Value, before.AddSeconds(-1), after.AddSeconds(1));
        _boxRepositoryMock.Verify(r => r.UpdateAsync(It.Is<DomainEntites.Box>(b => b.Used == false)), Times.Once);
    }

    [Fact]
    public async Task CreateDeliveredAsync_WhenBoxNotFound_ThrowsKeyNotFound()
    {
        _boxRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(),
                It.IsAny<Func<IQueryable<DomainEntites.Box>, IOrderedQueryable<DomainEntites.Box>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([]);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateDeliveredAsync(new AssyBoxDelivered { BoxNames = ["MISSING"] }));
        Assert.Contains("Boxes not found: MISSING", ex.Message);
    }

    [Fact]
    public async Task CreateDeliveredAsync_WhenBoxNotUsed_ThrowsInvalidOperation()
    {
        _boxRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(),
                It.IsAny<Func<IQueryable<DomainEntites.Box>, IOrderedQueryable<DomainEntites.Box>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([new DomainEntites.Box { Id = 5, Name = "BOX-A", Used = false }]);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateDeliveredAsync(new AssyBoxDelivered { BoxNames = ["BOX-A"] }));
        Assert.Equal("Boxes are not used yet: BOX-A.", ex.Message);
    }

    [Fact]
    public async Task CreateDeliveredAsync_WhenNoAssyBoxRecord_ThrowsKeyNotFound()
    {
        _boxRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(),
                It.IsAny<Func<IQueryable<DomainEntites.Box>, IOrderedQueryable<DomainEntites.Box>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([new DomainEntites.Box { Id = 5, Name = "BOX-A", Used = true }]);

        _assyBoxRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<AssyBox, bool>>>(),
                It.IsAny<Func<IQueryable<AssyBox>, IOrderedQueryable<AssyBox>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([]);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateDeliveredAsync(new AssyBoxDelivered { BoxNames = ["BOX-A"] }));
        Assert.Contains("No active AssyBox records found for: BOX-A", ex.Message);
    }
}
