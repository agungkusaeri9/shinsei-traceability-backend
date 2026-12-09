using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.AssyFinishTests;

public class AssyFinishServiceTests
{
    private readonly Mock<IAssyFinishRepository> _assyFinishRepositoryMock;
    private readonly Mock<IAssyRegisterRepository> _assyRegisterRepositoryMock;
    private readonly Mock<IPartHistoryRepository> _partHistoryRepositoryMock;
    private readonly AssyFinishService _sut;

    public AssyFinishServiceTests()
    {
        AssyFinishMappingConfig.Register();

        _assyFinishRepositoryMock = new Mock<IAssyFinishRepository>(MockBehavior.Strict);
        _assyRegisterRepositoryMock = new Mock<IAssyRegisterRepository>(MockBehavior.Strict);
        _partHistoryRepositoryMock = new Mock<IPartHistoryRepository>(MockBehavior.Strict);

        _sut = new AssyFinishService(
            _assyFinishRepositoryMock.Object,
            _assyRegisterRepositoryMock.Object,
            _partHistoryRepositoryMock.Object
        );
    }

    [Fact]
    public async Task CreateAsync_WhenAssyRegisterExists_CreatesAssyFinishAndPartHistories()
    {
        var dto = new AssyFinishCreateDto
        {
            AssyRegisterId = 10,
            BoxCode = "BOX-001",
            AreaId = 7,
            PartBatchIds = new List<int> { 100, 101 }
        };

        var assyRegister = new AssyRegister
        {
            Id = dto.AssyRegisterId,
            ProductionNumber = "PRD-001"
        };

        var savedEntity = new AssyFinish
        {
            Id = 5,
            AssyRegisterId = dto.AssyRegisterId,
            BoxCode = dto.BoxCode
        };

        _assyRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(dto.AssyRegisterId))
            .ReturnsAsync(assyRegister);

        _partHistoryRepositoryMock
            .Setup(r => r.AddAsync(It.Is<PartHistory>(ph => ph.PartBatchId == 100 && ph.AreaId == dto.AreaId)))
            .ReturnsAsync((PartHistory ph) => ph);

        _partHistoryRepositoryMock
            .Setup(r => r.AddAsync(It.Is<PartHistory>(ph => ph.PartBatchId == 101 && ph.AreaId == dto.AreaId)))
            .ReturnsAsync((PartHistory ph) => ph);

        _assyFinishRepositoryMock
            .Setup(r => r.AddAsync(It.Is<AssyFinish>(af =>
                af.AssyRegisterId == dto.AssyRegisterId &&
                af.BoxCode == dto.BoxCode)))
            .ReturnsAsync(savedEntity);

        var result = await _sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(savedEntity.Id, result.Id);
        Assert.Equal(dto.AssyRegisterId, result.AssyRegisterId);
        Assert.Equal(dto.BoxCode, result.BoxCode);

        _assyRegisterRepositoryMock.VerifyAll();
        _partHistoryRepositoryMock.VerifyAll();
        _assyFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenAssyRegisterNotFound_ThrowsKeyNotFoundException()
    {
        var dto = new AssyFinishCreateDto
        {
            AssyRegisterId = 999,
            BoxCode = "BOX-404",
            AreaId = 1
        };

        _assyRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(dto.AssyRegisterId))
            .ReturnsAsync((AssyRegister?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));

        Assert.Equal("Assy register not found", ex.Message);
        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var entity = new AssyFinish
        {
            Id = 8,
            AssyRegisterId = 3,
            BoxCode = "BOX-008"
        };

        _assyFinishRepositoryMock
            .Setup(r => r.GetByIdAsync(entity.Id))
            .ReturnsAsync(entity);

        var result = await _sut.GetByIdAsync(entity.Id);

        Assert.NotNull(result);
        Assert.Equal(entity.Id, result.Id);
        Assert.Equal(entity.AssyRegisterId, result.AssyRegisterId);
        Assert.Equal(entity.BoxCode, result.BoxCode);

        _assyFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        _assyFinishRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((AssyFinish?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetByIdAsync(99));

        Assert.Equal("Assy finish not found", ex.Message);
        _assyFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_DeletesEntity()
    {
        var entity = new AssyFinish
        {
            Id = 3,
            AssyRegisterId = 1,
            BoxCode = "BOX-003"
        };

        _assyFinishRepositoryMock
            .Setup(r => r.GetByIdAsync(entity.Id))
            .ReturnsAsync(entity);

        _assyFinishRepositoryMock
            .Setup(r => r.DeleteAsync(entity))
            .Returns(Task.CompletedTask);

        await _sut.DeleteAsync(entity.Id);

        _assyFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        _assyFinishRepositoryMock
            .Setup(r => r.GetByIdAsync(3))
            .ReturnsAsync((AssyFinish?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteAsync(3));

        Assert.Equal("Assy finish not found", ex.Message);
        _assyFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetDetailAsync_WhenAssyRegisterExists_ReturnsMappedDetailDto()
    {
        const string smtLotNumber = "001.27022026.120000";
        var order = new Order
        {
            Id = 12,
            OrderNumber = "ORD-12",
            OrderPoLotId = 1,
            OrderPoLot = new OrderPoLot
            {
                Id = 1,
                OrderPOId = 1,
                OrderPO = new OrderPO { Id = 1, PONumber = "PO-12" },
                OrderLotId = 1,
                OrderLot = new OrderLot { Id = 1, LotNumber = "LOT-12" }
            },
            PCBModelFace = 'F',
            OrderType = "Mass",
            Date = DateTime.UtcNow
        };

        var assyRegister = new AssyRegister
        {
            Id = 4,
            OrderId = order.Id,
            Order = order,
            SmtFinishId = 9,
            SmtFinish = new SmtPartFinish
            {
                Id = 9,
                RunningNumber = 1,
                LotDate = new DateTime(2026, 2, 27, 12, 0, 0)
            },
            ProductionNumber = "PRD-001"
        };

        _assyRegisterRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<AssyRegister, bool>>>(), "Order.OrderPoLot.OrderPO,Order.OrderPoLot.OrderLot"))
            .ReturnsAsync(assyRegister);

        var result = await _sut.GetDetailAsync(smtLotNumber);

        Assert.NotNull(result);
        Assert.Equal(assyRegister.Id, result.AssyRegisterId);
        Assert.Equal(assyRegister.ProductionNumber, result.ProductionNumber);
        Assert.NotNull(result.Order);
        Assert.Equal(order.Id, result.Order.Id);
        Assert.Equal(order.OrderNumber, result.Order.OrderNumber);

        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetDetailAsync_WhenAssyRegisterNotFound_ThrowsKeyNotFoundException()
    {
        const string smtLotNumber = "999.28022026.120000";

        _assyRegisterRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<AssyRegister, bool>>>(), "Order.OrderPoLot.OrderPO,Order.OrderPoLot.OrderLot"))
            .ReturnsAsync((AssyRegister?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetDetailAsync(smtLotNumber));

        Assert.Equal("Assy register not found", ex.Message);
        _assyRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetPaginatedAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var filter = new AssyFinishFilter
        {
            Page = 2,
            Limit = 5
        };

        var entities = new List<AssyFinish>
        {
            new() { Id = 1, AssyRegisterId = 10, BoxCode = "BOX-001" },
            new() { Id = 2, AssyRegisterId = 11, BoxCode = "BOX-002" }
        };

        var repoResult = new PaginatedList<AssyFinish>(
            entities,
            page: 2,
            limit: 5,
            totalPages: 3,
            total: 12
        );

        _assyFinishRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                null,
                It.IsAny<Func<IQueryable<AssyFinish>, IOrderedQueryable<AssyFinish>>>(),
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
        Assert.Equal("BOX-001", result.Items[0].BoxCode);

        _assyFinishRepositoryMock.VerifyAll();
    }
}

