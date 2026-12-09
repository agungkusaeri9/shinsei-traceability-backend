using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.AssyRegisterTests;

public class AssyRegisterServiceTests
{
    private readonly Mock<IAssyRegisterRepository> _assyRegisterRepositoryMock;
    private readonly Mock<ISmtPartFinishRepository> _smtPartFinishRepositoryMock;
    private readonly Mock<IPartHistoryRepository> _partHistoryRepositoryMock;
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<ILineRepository> _lineRepositoryMock;
    private readonly AssyRegisterService _sut;

    public AssyRegisterServiceTests()
    {
        _assyRegisterRepositoryMock = new Mock<IAssyRegisterRepository>(MockBehavior.Strict);
        _smtPartFinishRepositoryMock = new Mock<ISmtPartFinishRepository>(MockBehavior.Strict);
        _partHistoryRepositoryMock = new Mock<IPartHistoryRepository>(MockBehavior.Strict);
        _orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        _userRepositoryMock = new Mock<IUserRepository>(MockBehavior.Strict);
        _lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);

        _sut = new AssyRegisterService(
            _partHistoryRepositoryMock.Object,
            _assyRegisterRepositoryMock.Object,
            _smtPartFinishRepositoryMock.Object,
            _orderRepositoryMock.Object,
            _userRepositoryMock.Object,
            _lineRepositoryMock.Object
        );
    }

    private static AssyRegisterCreateDto BuildCreateDto(
        int orderId = 1,
        int workerId = 10,
        int lineId = 20,
        int smtFinishId = 30,
        int areaId = 5,
        string productionNumber = "PRD-00127022026")
    {
        return new AssyRegisterCreateDto
        {
            OrderId = orderId,
            WorkerId = workerId,
            LineId = lineId,
            SmtFinishId = smtFinishId,
            AreaId = areaId,
            ProductionNumber = productionNumber
        };
    }

    [Fact]
    public async Task CreateAsync_WhenValidationPasses_CreatesRegisterAndPartHistoriesAndReturnsDto()
    {
        var dto = BuildCreateDto();

        var savedAssy = new AssyRegister
        {
            Id = 7,
            OrderId = dto.OrderId,
            WorkerId = dto.WorkerId,
            LineId = dto.LineId,
            SmtFinishId = dto.SmtFinishId,
            ProductionNumber = "P001",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var orderWithItems = new Order
        {
            Id = dto.OrderId,
            OrderItems = new List<OrderItem>
            {
                new OrderItem { Id = 1, PartBatchId = 100 },
                new OrderItem { Id = 2, PartBatchId = 101 }
            }
        };

        _assyRegisterRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<AssyRegister, bool>>>()))
            .ReturnsAsync(true);
        _smtPartFinishRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<SmtPartFinish, bool>>>()))
            .ReturnsAsync(true);
        _orderRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        _userRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(true);
        _lineRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>()))
            .ReturnsAsync(true);

        _assyRegisterRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<AssyRegister>()))
            .ReturnsAsync(savedAssy);

        _orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), "OrderItems"))
            .ReturnsAsync(orderWithItems);

        _partHistoryRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<PartHistory>()))
            .ReturnsAsync((PartHistory ph) => ph);

        var result = await _sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(7, result.Id);
        Assert.Equal(dto.OrderId, result.OrderId);
        Assert.Equal(dto.WorkerId, result.WorkerId);
        Assert.Equal(dto.LineId, result.LineId);
        Assert.Equal(dto.SmtFinishId, result.SmtFinishId);

        _partHistoryRepositoryMock.Verify(
            r => r.AddAsync(It.Is<PartHistory>(ph => ph.PartBatchId == 100 && ph.AreaId == dto.AreaId)),
            Times.Once);
        _partHistoryRepositoryMock.Verify(
            r => r.AddAsync(It.Is<PartHistory>(ph => ph.PartBatchId == 101 && ph.AreaId == dto.AreaId)),
            Times.Once);

        _assyRegisterRepositoryMock.VerifyAll();
        _smtPartFinishRepositoryMock.VerifyAll();
        _partHistoryRepositoryMock.VerifyAll();
        _orderRepositoryMock.VerifyAll();
        _userRepositoryMock.VerifyAll();
        _lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenOrderCheckFails_ThrowsKeyNotFoundException()
    {
        var dto = BuildCreateDto();

        _assyRegisterRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<AssyRegister, bool>>>()))
            .ReturnsAsync(false);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        Assert.Equal("Order not found", ex.Message);

        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenSmtPartFinishNotFound_ThrowsKeyNotFoundException()
    {
        var dto = BuildCreateDto(smtFinishId: 999);

        _assyRegisterRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<AssyRegister, bool>>>()))
            .ReturnsAsync(true);
        _smtPartFinishRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<SmtPartFinish, bool>>>()))
            .ReturnsAsync(false);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        Assert.Equal("Smt part finish not found", ex.Message);

        _assyRegisterRepositoryMock.VerifyAll();
        _smtPartFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenWorkerNotFound_ThrowsKeyNotFoundException()
    {
        var dto = BuildCreateDto(workerId: 999);

        _assyRegisterRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<AssyRegister, bool>>>()))
            .ReturnsAsync(true);
        _smtPartFinishRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<SmtPartFinish, bool>>>()))
            .ReturnsAsync(true);
        _orderRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        _userRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(false);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        Assert.Equal("Worker not found", ex.Message);

        _assyRegisterRepositoryMock.VerifyAll();
        _userRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenLineNotFound_ThrowsKeyNotFoundException()
    {
        var dto = BuildCreateDto(lineId: 999);

        _assyRegisterRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<AssyRegister, bool>>>()))
            .ReturnsAsync(true);
        _smtPartFinishRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<SmtPartFinish, bool>>>()))
            .ReturnsAsync(true);
        _orderRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        _userRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(true);
        _lineRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>()))
            .ReturnsAsync(false);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        Assert.Equal("Line not found", ex.Message);

        _lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenPartHistoryInsertFails_ThrowsAndStopsFurtherPartHistoryWrites()
    {
        var dto = BuildCreateDto();
        var savedAssy = new AssyRegister
        {
            Id = 7,
            OrderId = dto.OrderId,
            WorkerId = dto.WorkerId,
            LineId = dto.LineId,
            SmtFinishId = dto.SmtFinishId,
            ProductionNumber = dto.ProductionNumber,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var orderWithItems = new Order
        {
            Id = dto.OrderId,
            OrderItems = new List<OrderItem>
            {
                new() { Id = 1, PartBatchId = 100 },
                new() { Id = 2, PartBatchId = 101 }
            }
        };

        _assyRegisterRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<AssyRegister, bool>>>()))
            .ReturnsAsync(true);
        _smtPartFinishRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<SmtPartFinish, bool>>>()))
            .ReturnsAsync(true);
        _orderRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        _userRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(true);
        _lineRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>()))
            .ReturnsAsync(true);

        _assyRegisterRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<AssyRegister>()))
            .ReturnsAsync(savedAssy);

        _orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), "OrderItems"))
            .ReturnsAsync(orderWithItems);

        _partHistoryRepositoryMock
            .Setup(r => r.AddAsync(It.Is<PartHistory>(ph => ph.PartBatchId == 100 && ph.AreaId == dto.AreaId)))
            .ThrowsAsync(new InvalidOperationException("insert failed"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(dto));
        Assert.Equal("insert failed", ex.Message);

        _partHistoryRepositoryMock.Verify(
            r => r.AddAsync(It.Is<PartHistory>(ph => ph.PartBatchId == 100 && ph.AreaId == dto.AreaId)),
            Times.Once);
        _partHistoryRepositoryMock.Verify(
            r => r.AddAsync(It.Is<PartHistory>(ph => ph.PartBatchId == 101 && ph.AreaId == dto.AreaId)),
            Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var entity = new AssyRegister
        {
            Id = 5,
            OrderId = 1,
            WorkerId = 10,
            LineId = 20,
            SmtFinishId = 30,
            ProductionNumber = "P001",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _assyRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(entity);

        var result = await _sut.GetByIdAsync(5);

        Assert.NotNull(result);
        Assert.Equal(5, result.Id);
        Assert.Equal(1, result.OrderId);
        Assert.Equal(10, result.WorkerId);
        Assert.Equal(20, result.LineId);
        Assert.Equal(30, result.SmtFinishId);

        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        _assyRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((AssyRegister?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetByIdAsync(99));
        Assert.Equal("Assy register not found", ex.Message);

        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_DeletesEntity()
    {
        var entity = new AssyRegister { Id = 3 };

        _assyRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(3))
            .ReturnsAsync(entity);
        _assyRegisterRepositoryMock
            .Setup(r => r.DeleteAsync(entity))
            .Returns(Task.CompletedTask);

        await _sut.DeleteAsync(3);

        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        _assyRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(3))
            .ReturnsAsync((AssyRegister?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteAsync(3));
        Assert.Equal("Assy register not found", ex.Message);

        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetPaginatedAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var filter = new AssyRegisterFilter { Page = 2, Limit = 5 };
        var entities = new List<AssyRegister>
        {
            new() { Id = 1, OrderId = 1, WorkerId = 1, LineId = 1, SmtFinishId = 1, ProductionNumber = "P1" },
            new() { Id = 2, OrderId = 2, WorkerId = 2, LineId = 2, SmtFinishId = 2, ProductionNumber = "P2" }
        };
        var repoResult = new PaginatedList<AssyRegister>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        _assyRegisterRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                null,
                It.IsAny<Func<IQueryable<AssyRegister>, IOrderedQueryable<AssyRegister>>>(),
                ""))
            .ReturnsAsync(repoResult);

        var result = await _sut.GetPaginatedAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Page);
        Assert.Equal(5, result.Limit);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(12, result.Total);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, result.Items[0].Id);

        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetDetailAsync_WhenSmtLotNumberValid_ReturnsOrderDto()
    {
        var smtLotNumber = "001.27022026.120000"; // 001 + 27022026.120000 (ddMMyyyy.HHmmss)
        var number = 1;
        var date = new DateTime(2026, 2, 27, 12, 0, 0);

        var smtPartFinish = new SmtPartFinish
        {
            Id = 1,
            RunningNumber = number,
            LotDate = date,
            OrderAndSmtLots = new List<OrderAndSmtLot>
            {
                new()
                {
                    OrderId = 10,
                    SmtPartFinishId = 1,
                    Order = new Order
                    {
                        Id = 10,
                        OrderNumber = "ORD10",
                        OrderPoLotId = 1,
                        OrderPoLot = new OrderPoLot
                        {
                            Id = 1,
                            OrderPOId = 1,
                            OrderPO = new OrderPO { Id = 1, PONumber = "PO1" },
                            OrderLotId = 1,
                            OrderLot = new OrderLot { Id = 1, LotNumber = "LOT1" }
                        },
                        PCBModelFace = 'F',
                        OrderType = "Type1",
                        Date = DateTime.UtcNow
                    }
                }
            }
        };

        _smtPartFinishRepositoryMock
            .Setup(r => r.GetByAsync(
                It.IsAny<Expression<Func<SmtPartFinish, bool>>>(),
                "OrderAndSmtLots.Order.OrderPoLot.OrderPO,OrderAndSmtLots.Order.OrderPoLot.OrderLot"))
            .ReturnsAsync(smtPartFinish);

        var result = await _sut.GetDetailAsync(smtLotNumber);

        Assert.NotNull(result);
        Assert.Equal("PRD-001.27022026.120000", result.ProductionNumber);
        Assert.Equal(10, result.Order.Id);
        Assert.Equal("ORD10", result.Order.OrderNumber);

        _smtPartFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetDetailAsync_WhenSmtPartFinishNotFound_ThrowsKeyNotFoundException()
    {
        var smtLotNumber = "999.28022026.120000";

        _smtPartFinishRepositoryMock
            .Setup(r => r.GetByAsync(
                It.IsAny<Expression<Func<SmtPartFinish, bool>>>(),
                "OrderAndSmtLots.Order.OrderPoLot.OrderPO,OrderAndSmtLots.Order.OrderPoLot.OrderLot"))
            .ReturnsAsync((SmtPartFinish?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetDetailAsync(smtLotNumber));
        Assert.Equal("Smt part finish not found", ex.Message);

        _smtPartFinishRepositoryMock.VerifyAll();
    }
}
