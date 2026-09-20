using System.Linq.Expressions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.AssyTests;

public class AssyServiceTests
{
    private readonly Mock<IGenericRepository<Assy>> _assyRepositoryMock;
    private readonly Mock<IGenericRepository<AssyBox>> _assyBoxRepositoryMock;
    private readonly Mock<IGenericRepository<OrderLot>> _orderLotRepositoryMock;
    private readonly Mock<IGenericRepository<Box>> _boxRepositoryMock;
    private readonly Mock<IPartBatchRepository> _partBatchRepositoryMock;
    private readonly Mock<ICurrentUserService> _currentUserServiceMock;
    private readonly AssyService _sut;

    public AssyServiceTests()
    {
        _assyRepositoryMock = new Mock<IGenericRepository<Assy>>(MockBehavior.Strict);
        _assyBoxRepositoryMock = new Mock<IGenericRepository<AssyBox>>(MockBehavior.Strict);
        _orderLotRepositoryMock = new Mock<IGenericRepository<OrderLot>>(MockBehavior.Strict);
        _boxRepositoryMock = new Mock<IGenericRepository<Box>>(MockBehavior.Strict);
        _partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        _currentUserServiceMock = new Mock<ICurrentUserService>(MockBehavior.Strict);

        _currentUserServiceMock.Setup(u => u.UserId).Returns(42);

        _sut = new AssyService(
            _assyRepositoryMock.Object,
            _assyBoxRepositoryMock.Object,
            _orderLotRepositoryMock.Object,
            _boxRepositoryMock.Object,
            _partBatchRepositoryMock.Object,
            _currentUserServiceMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ReturnsAssyDtos()
    {
        var dto = new AssyCreateDto { LotId = 1, Stks = new List<string> { "STK001", "STK002" } };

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
                new() { Id = 10, StkNumber = "STK001" },
                new() { Id = 20, StkNumber = "STK002" }
            });

        _assyRepositoryMock
            .SetupSequence(r => r.AddAsync(It.IsAny<Assy>()))
            .ReturnsAsync(new Assy { Id = 100, LotId = 1, PartBatchId = 10, UserId = 42, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow })
            .ReturnsAsync(new Assy { Id = 101, LotId = 1, PartBatchId = 20, UserId = 42, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });

        var result = await _sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal("LOT-1", result[0].LotNumber);
        Assert.Equal("STK001", result[0].StkNumber);
        Assert.Equal(10, result[0].PartBatchId);
        Assert.Equal(42, result[0].UserId);
        Assert.Equal("STK002", result[1].StkNumber);
        Assert.Equal(20, result[1].PartBatchId);
        _assyRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Assy>()), Times.Exactly(2));
    }

    [Fact]
    public async Task CreateAsync_WhenStksEmpty_ThrowsInvalidOperation()
    {
        var dto = new AssyCreateDto { LotId = 1, Stks = new List<string>() };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(dto));
        Assert.Equal("At least one STK number is required.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenStksNull_ThrowsInvalidOperation()
    {
        var dto = new AssyCreateDto { LotId = 1, Stks = null! };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(dto));
        Assert.Equal("At least one STK number is required.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenLotNotFound_ThrowsKeyNotFound()
    {
        var dto = new AssyCreateDto { LotId = 99, Stks = new List<string> { "STK001" } };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((OrderLot?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        Assert.Contains("OrderLot with ID 99 not found", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenStkNotFound_ThrowsKeyNotFound()
    {
        var dto = new AssyCreateDto { LotId = 1, Stks = new List<string> { "STK001", "STK_MISSING" } };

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
        var dto = new AssyCreateDto { LotId = 1, Stks = new List<string> { "STK001", "STK001" } };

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

        Assert.Single(result);
        Assert.Equal("STK001", result[0].StkNumber);
        _assyRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Assy>()), Times.Once);
    }

    // --- FinishAsync tests ---

    [Fact]
    public async Task FinishAsync_WhenBoxNotUsed_CreatesAndReturnsDto()
    {
        var dto = new AssyBoxCreateDto { LotId = 1, BoxId = 5 };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        _boxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new Box { Id = 5, Name = "BOX-A", Used = false });

        _assyBoxRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<AssyBox>()))
            .ReturnsAsync(new AssyBox { Id = 200, LotId = 1, BoxId = 5, UserId = 42, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });

        _boxRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<Box>()))
            .ReturnsAsync((Box b) => b);

        var result = await _sut.FinishAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(200, result.Id);
        Assert.Equal(1, result.LotId);
        Assert.Equal("LOT-1", result.LotNumber);
        Assert.Equal(5, result.BoxId);
        Assert.Equal("BOX-A", result.BoxName);
        Assert.Equal(42, result.UserId);
        _assyBoxRepositoryMock.Verify(r => r.AddAsync(It.IsAny<AssyBox>()), Times.Once);
        _boxRepositoryMock.Verify(r => r.UpdateAsync(It.Is<Box>(b => b.Used == true)), Times.Once);
    }

    [Fact]
    public async Task FinishAsync_WhenBoxUsedBySameLot_UpdatesAndReturnsDto()
    {
        var dto = new AssyBoxCreateDto { LotId = 1, BoxId = 5 };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        _boxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new Box { Id = 5, Name = "BOX-A", Used = true });

        _assyBoxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<AssyBox, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new AssyBox { Id = 100, LotId = 1, BoxId = 5, UserId = 42, CreatedAt = DateTime.UtcNow.AddDays(-1), UpdatedAt = DateTime.UtcNow.AddDays(-1) });

        _assyBoxRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<AssyBox>()))
            .ReturnsAsync((AssyBox b) => b);

        var before = DateTime.UtcNow;
        var result = await _sut.FinishAsync(dto);
        var after = DateTime.UtcNow;

        Assert.NotNull(result);
        Assert.Equal(100, result.Id);
        Assert.Equal("LOT-1", result.LotNumber);
        Assert.Equal("BOX-A", result.BoxName);
        Assert.InRange(result.UpdatedAt!.Value, before.AddSeconds(-1), after.AddSeconds(1));
        _assyBoxRepositoryMock.Verify(r => r.AddAsync(It.IsAny<AssyBox>()), Times.Never);
    }

    [Fact]
    public async Task FinishAsync_WhenLotNotFound_ThrowsKeyNotFound()
    {
        var dto = new AssyBoxCreateDto { LotId = 99, BoxId = 5 };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((OrderLot?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.FinishAsync(dto));
        Assert.Contains("OrderLot with ID 99 not found", ex.Message);
    }

    [Fact]
    public async Task FinishAsync_WhenBoxNotFound_ThrowsKeyNotFound()
    {
        var dto = new AssyBoxCreateDto { LotId = 1, BoxId = 99 };

        _orderLotRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" });

        _boxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Box?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.FinishAsync(dto));
        Assert.Contains("Box with ID 99 not found", ex.Message);
    }

    [Fact]
    public async Task FinishAsync_WhenBoxUsedByDifferentLot_ThrowsInvalidOperation()
    {
        var dto = new AssyBoxCreateDto { LotId = 1, BoxId = 5 };

        _orderLotRepositoryMock
            .SetupSequence(r => r.GetByAsync(It.IsAny<Expression<Func<OrderLot, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderLot { Id = 1, LotNumber = "LOT-1" })
            .ReturnsAsync(new OrderLot { Id = 2, LotNumber = "LOT-OTHER" });

        _boxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new Box { Id = 5, Name = "BOX-A", Used = true });

        _assyBoxRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<AssyBox, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new AssyBox { Id = 100, LotId = 2, BoxId = 5, UserId = 99 });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.FinishAsync(dto));
        Assert.Contains("Box is already used by lot LOT-OTHER", ex.Message);
    }
}