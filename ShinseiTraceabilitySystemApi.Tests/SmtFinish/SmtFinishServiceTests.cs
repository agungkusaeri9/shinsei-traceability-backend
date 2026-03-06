using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.SmtFinishTests;

public class SmtFinishServiceTests
{
    private readonly Mock<ISmtPartFinishRepository> _smtPartFinishRepositoryMock;
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly SmtFinishService _sut;

    static SmtFinishServiceTests()
    {
        SmtPartFinishMappingConfig.Register();
    }

    public SmtFinishServiceTests()
    {
        _smtPartFinishRepositoryMock = new Mock<ISmtPartFinishRepository>(MockBehavior.Strict);
        _orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);

        _sut = new SmtFinishService(
            _smtPartFinishRepositoryMock.Object,
            _orderRepositoryMock.Object
        );
    }

    [Fact]
    public async Task CreateAsync_WhenOrderExistsAndNoPreviousFinish_CreatesWithSequenceOneAndReturnsDto()
    {
        var dto = new SmtPartFinishCreateDto
        {
            OrderNumber = "ORD001",
            Quantity = 100
        };

        var order = new Order
        {
            Id = 1,
            OrderNumber = "ORD001"
        };

        var today = DateOnly.FromDateTime(DateTime.Now);

        _orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), ""))
            .ReturnsAsync(order);

        _smtPartFinishRepositoryMock
            .Setup(r => r.GetLastAsync())
            .ReturnsAsync((SmtPartFinish?)null);

        var savedEntity = new SmtPartFinish
        {
            Id = 5,
            OrderId = order.Id,
            Order = order,
            Quantity = dto.Quantity,
            RunningNumber = 1,
            LotDate = today,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _smtPartFinishRepositoryMock
            .Setup(r => r.AddAsync(It.Is<SmtPartFinish>(x =>
                x.OrderId == order.Id &&
                x.Quantity == dto.Quantity &&
                x.RunningNumber == 1 &&
                x.LotDate == today)))
            .ReturnsAsync(savedEntity);

        var result = await _sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(5, result.Id);
        Assert.Equal(dto.Quantity, result.Quantity);
        Assert.Equal("ORD001", result.OrderNumber);
        Assert.False(string.IsNullOrEmpty(result.LotNumber));

        _orderRepositoryMock.VerifyAll();
        _smtPartFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenOrderNotFound_ThrowsKeyNotFoundException()
    {
        var dto = new SmtPartFinishCreateDto
        {
            OrderNumber = "MISSING",
            Quantity = 50
        };

        _orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), ""))
            .ReturnsAsync((Order?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));
        Assert.Contains("Order with OrderNumber", ex.Message);
        Assert.Contains("MISSING", ex.Message);

        _orderRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenPreviousFinishExistsSameDay_IncrementsRunningNumber()
    {
        var dto = new SmtPartFinishCreateDto
        {
            OrderNumber = "ORD002",
            Quantity = 200
        };

        var order = new Order { Id = 2, OrderNumber = "ORD002" };
        var today = DateOnly.FromDateTime(DateTime.Now);
        var lastFinish = new SmtPartFinish
        {
            Id = 10,
            RunningNumber = 5,
            LotDate = today
        };

        _orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), ""))
            .ReturnsAsync(order);

        _smtPartFinishRepositoryMock
            .Setup(r => r.GetLastAsync())
            .ReturnsAsync(lastFinish);

        var savedEntity = new SmtPartFinish
        {
            Id = 11,
            OrderId = order.Id,
            Order = order,
            Quantity = dto.Quantity,
            RunningNumber = 6,
            LotDate = today,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _smtPartFinishRepositoryMock
            .Setup(r => r.AddAsync(It.Is<SmtPartFinish>(x =>
                x.RunningNumber == 6 &&
                x.LotDate == today)))
            .ReturnsAsync(savedEntity);

        var result = await _sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(6, savedEntity.RunningNumber);

        _orderRepositoryMock.VerifyAll();
        _smtPartFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var entity = new SmtPartFinish
        {
            Id = 7,
            OrderId = 1,
            Order = new Order { OrderNumber = "ORD007" },
            Quantity = 50,
            RunningNumber = 1,
            LotDate = DateOnly.FromDateTime(DateTime.Now),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow
        };

        _smtPartFinishRepositoryMock
            .Setup(r => r.GetByIdAsync(7))
            .ReturnsAsync(entity);

        var result = await _sut.GetByIdAsync(7);

        Assert.NotNull(result);
        Assert.Equal(7, result.Id);
        Assert.Equal(50, result.Quantity);
        Assert.Equal("ORD007", result.OrderNumber);

        _smtPartFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        _smtPartFinishRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((SmtPartFinish?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetByIdAsync(99));
        Assert.Equal("Part finish not found", ex.Message);

        _smtPartFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_DeletesEntity()
    {
        var entity = new SmtPartFinish { Id = 3 };

        _smtPartFinishRepositoryMock
            .Setup(r => r.GetByIdAsync(3))
            .ReturnsAsync(entity);

        _smtPartFinishRepositoryMock
            .Setup(r => r.DeleteAsync(entity))
            .Returns(Task.CompletedTask);

        await _sut.DeleteAsync(3);

        _smtPartFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        _smtPartFinishRepositoryMock
            .Setup(r => r.GetByIdAsync(3))
            .ReturnsAsync((SmtPartFinish?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteAsync(3));
        Assert.Equal("Part finish not found", ex.Message);

        _smtPartFinishRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetPaginatedAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var filter = new SmtPartFinishFilter
        {
            Page = 2,
            Limit = 5
        };

        var entities = new List<SmtPartFinish>
        {
            new()
            {
                Id = 1,
                OrderId = 1,
                Order = new Order { OrderNumber = "O1" },
                Quantity = 10,
                RunningNumber = 1,
                LotDate = DateOnly.FromDateTime(DateTime.Now)
            },
            new()
            {
                Id = 2,
                OrderId = 2,
                Order = new Order { OrderNumber = "O2" },
                Quantity = 20,
                RunningNumber = 2,
                LotDate = DateOnly.FromDateTime(DateTime.Now)
            }
        };

        var repoResult = new PaginatedList<SmtPartFinish>(
            entities,
            page: 2,
            limit: 5,
            totalPages: 3,
            total: 12
        );

        _smtPartFinishRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                null,
                It.IsAny<Func<IQueryable<SmtPartFinish>, IOrderedQueryable<SmtPartFinish>>>(),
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
        Assert.Equal(10, result.Items[0].Quantity);

        _smtPartFinishRepositoryMock.VerifyAll();
    }
}
