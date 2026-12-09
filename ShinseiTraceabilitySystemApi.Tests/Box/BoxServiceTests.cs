using System.Linq.Expressions;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using DomainEntites = ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Tests.BoxTests;

public class BoxServiceTests
{
    private readonly Mock<IGenericRepository<DomainEntites.Box>> _repoMock;
    private readonly BoxService _sut;

    public BoxServiceTests()
    {
        _repoMock = new Mock<IGenericRepository<DomainEntites.Box>>(MockBehavior.Strict);
        _sut = new BoxService(
            _repoMock.Object,
            new Mock<IGenericRepository<AssyBox>>().Object,
            new Mock<IGenericRepository<OrderPO>>().Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenDataExists_ReturnsPaginatedList()
    {
        var filter = new BaseFilter { Page = 1, Limit = 10 };
        var entities = new List<Box>
        {
            new() { Id = 1, Name = "BOX-A", Used = false, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new() { Id = 2, Name = "BOX-B", Used = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };
        var paged = new PaginatedList<Box>(entities, page: 1, limit: 10, totalPages: 1, total: 2);

        _repoMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<Expression<Func<DomainEntites.Box, bool>>?>(),
                It.IsAny<Func<IQueryable<DomainEntites.Box>, IOrderedQueryable<DomainEntites.Box>>?>(),
                It.IsAny<string>()))
            .ReturnsAsync(paged);

        var result = await _sut.GetAllAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("BOX-A", result.Items[0].Name);
        Assert.False(result.Items[0].Used);
        Assert.Equal("BOX-B", result.Items[1].Name);
        Assert.True(result.Items[1].Used);
    }

    [Fact]
    public async Task GetAllWithoutPagination_WhenDataExists_ReturnsList()
    {
        var filter = new BaseFilter();
        var entities = new List<Box>
        {
            new() { Id = 1, Name = "BOX-A", Used = false }
        };

        _repoMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<DomainEntites.Box, bool>>?>(),
                It.IsAny<Func<IQueryable<DomainEntites.Box>, IOrderedQueryable<DomainEntites.Box>>?>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await _sut.GetAllWithoutPagination(filter);

        Assert.Single(result);
        Assert.Equal("BOX-A", result[0].Name);
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsDto()
    {
        var entity = new DomainEntites.Box { Id = 5, Name = "BOX-5", Used = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };

        _repoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(entity);

        var result = await _sut.GetByIdAsync(5);

        Assert.NotNull(result);
        Assert.Equal(5, result.Id);
        Assert.Equal("BOX-5", result.Name);
        Assert.True(result.Used);
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFound()
    {
        _repoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((DomainEntites.Box?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetByIdAsync(999));
        Assert.Equal("Box not found.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenNoDuplicate_CreatesAndReturnsDto()
    {
        var dto = new BoxCreateDto { Name = "BOX-NEW" };

        _repoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((DomainEntites.Box?)null);

        _repoMock
            .Setup(r => r.AddAsync(It.Is<DomainEntites.Box>(x => x.Name == "BOX-NEW")))
            .ReturnsAsync(new DomainEntites.Box { Id = 100, Name = "BOX-NEW", Used = false, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });

        var result = await _sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(100, result.Id);
        Assert.Equal("BOX-NEW", result.Name);
        Assert.False(result.Used);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<DomainEntites.Box>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateName_ThrowsInvalidCast()
    {
        var dto = new BoxCreateDto { Name = "BOX-EXISTING" };

        _repoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new DomainEntites.Box { Id = 1, Name = "BOX-EXISTING" });

        var ex = await Assert.ThrowsAsync<InvalidCastException>(() => _sut.CreateAsync(dto));
        Assert.Equal("Box already exists.", ex.Message);
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_UpdatesAndReturnsDto()
    {
        var dto = new BoxUpdateDto { Name = "BOX-UPDATED" };
        var existing = new DomainEntites.Box { Id = 10, Name = "BOX-OLD", Used = false, CreatedAt = DateTime.UtcNow.AddDays(-1), UpdatedAt = DateTime.UtcNow.AddDays(-1) };

        _repoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(existing);
        _repoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((DomainEntites.Box?)null);
        _repoMock
            .Setup(r => r.UpdateAsync(It.Is<DomainEntites.Box>(x => x.Id == 10 && x.Name == "BOX-UPDATED" && x.UpdatedAt != default)))
            .ReturnsAsync((DomainEntites.Box b) => b);

        var before = DateTime.UtcNow;
        var result = await _sut.UpdateAsync(10, dto);
        var after = DateTime.UtcNow;

        Assert.NotNull(result);
        Assert.Equal(10, result!.Id);
        Assert.Equal("BOX-UPDATED", result.Name);
        Assert.InRange(result.UpdatedAt!.Value, before.AddSeconds(-1), after.AddSeconds(1));
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFound()
    {
        var dto = new BoxUpdateDto { Name = "BOX-X" };

        _repoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync((DomainEntites.Box?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.UpdateAsync(10, dto));
        Assert.Equal("Box not found.", ex.Message);
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateName_ThrowsInvalidOperation()
    {
        var dto = new BoxUpdateDto { Name = "BOX-TAKEN" };
        var existing = new DomainEntites.Box { Id = 10, Name = "BOX-OLD" };

        _repoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(existing);
        _repoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<DomainEntites.Box, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new DomainEntites.Box { Id = 11, Name = "BOX-TAKEN" });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UpdateAsync(10, dto));
        Assert.Equal("Box with this name already exists.", ex.Message);
    }

    [Fact]
    public async Task DeleteAsync_WhenValid_Deletes()
    {
        var existing = new DomainEntites.Box { Id = 10, Name = "BOX-DEL" };

        _repoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(existing);
        _repoMock.Setup(r => r.DeleteAsync(existing)).Returns(Task.CompletedTask);

        var result = await _sut.DeleteAsync(10);

        Assert.True(result);
        _repoMock.Verify(r => r.DeleteAsync(existing), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFound()
    {
        _repoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync((DomainEntites.Box?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteAsync(10));
        Assert.Equal("Box not found.", ex.Message);
    }

    [Fact]
    public async Task GetByPONumberAsync_ReturnsOnlyUsedBoxes()
    {
        var assyBoxRepository = new Mock<IGenericRepository<AssyBox>>(MockBehavior.Strict);
        var orderPORepository = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var orderPO = new OrderPO { Id = 1, PONumber = "PO-1" };
        var orderLot = new OrderLot
        {
            Id = 1,
            LotNumber = "LOT-1",
            OrderPoLots =
            [
                new OrderPoLot
                {
                    Id = 1,
                    OrderPOId = orderPO.Id,
                    OrderPO = orderPO
                }
            ]
        };
        var assyBoxes = new List<AssyBox>
        {
            new()
            {
                Id = 1,
                LotId = orderLot.Id,
                OrderLot = orderLot,
                BoxId = 1,
                Box = new DomainEntites.Box { Id = 1, Name = "BOX-USED", Used = true }
            },
            new()
            {
                Id = 2,
                LotId = orderLot.Id,
                OrderLot = orderLot,
                BoxId = 2,
                Box = new DomainEntites.Box { Id = 2, Name = "BOX-UNUSED", Used = false }
            }
        };

        orderPORepository
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<OrderPO, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(orderPO);
        assyBoxRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<AssyBox, bool>>>(),
                It.IsAny<Func<IQueryable<AssyBox>, IOrderedQueryable<AssyBox>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync((
                Expression<Func<AssyBox, bool>> filter,
                Func<IQueryable<AssyBox>, IOrderedQueryable<AssyBox>>? _,
                string _,
                bool _) => assyBoxes.Where(filter.Compile()).ToList());

        var service = new BoxService(
            _repoMock.Object,
            assyBoxRepository.Object,
            orderPORepository.Object);

        var result = await service.GetByPONumberAsync(orderPO.PONumber);

        var box = Assert.Single(result);
        Assert.Equal("BOX-USED", box.Name);
        Assert.True(box.Used);
    }
}