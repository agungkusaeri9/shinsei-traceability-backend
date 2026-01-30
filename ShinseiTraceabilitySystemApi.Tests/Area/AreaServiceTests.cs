using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.Area;

public class AreaServiceTests
{
    private static AreaService CreateSut(Mock<IAreaRepository> areaRepositoryMock)
    {
        return new AreaService(areaRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        var filter = new AreaFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<ShinseiTraceabilitySystemApi.Domain.Entites.Area>
        {
            new() { Id = 10, Name = "A1", Description = "D1" },
            new() { Id = 11, Name = "A2", Description = "D2" }
        };
        var repoResult = new PaginatedList<ShinseiTraceabilitySystemApi.Domain.Entites.Area>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        areaRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.Area, bool>>?>(),
                It.IsAny<Func<IQueryable<ShinseiTraceabilitySystemApi.Domain.Entites.Area>, IOrderedQueryable<ShinseiTraceabilitySystemApi.Domain.Entites.Area>>?>(),
                It.IsAny<string>()))
            .ReturnsAsync(repoResult);

        var result = await sut.GetAllAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Page);
        Assert.Equal(5, result.Limit);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(12, result.Total);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(10, result.Items[0].Id);
        Assert.Equal("A1", result.Items[0].Name);
        Assert.Equal("D1", result.Items[0].Description);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_WhenRepositoryReturnsData_ReturnsMappedList()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        var filter = new AreaFilter();
        var entities = new List<ShinseiTraceabilitySystemApi.Domain.Entites.Area>
        {
            new() { Id = 1, Name = "Area A", Description = "Desc A" },
            new() { Id = 2, Name = "Area B", Description = null }
        };

        areaRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.Area, bool>>?>(),
                It.IsAny<Func<IQueryable<ShinseiTraceabilitySystemApi.Domain.Entites.Area>, IOrderedQueryable<ShinseiTraceabilitySystemApi.Domain.Entites.Area>>?>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("Area A", result[0].Name);
        Assert.Equal("Desc A", result[0].Description);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNoDuplicate_CreatesAndReturnsDto()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        var dto = new AreaCreateDto { Name = "Area X", Description = "Desc" };
        var saved = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 123, Name = "Area X", Description = "Desc" };

        areaRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.Area, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.Area?)null);

        areaRepositoryMock
            .Setup(r => r.AddAsync(It.Is<ShinseiTraceabilitySystemApi.Domain.Entites.Area>(x => x.Name == "Area X" && x.Description == "Desc")))
            .ReturnsAsync(saved);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(123, result.Id);
        Assert.Equal("Area X", result.Name);
        Assert.Equal("Desc", result.Description);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateExists_ThrowsInvalidCastException()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        var dto = new AreaCreateDto { Name = "Area X", Description = "Desc" };
        var existing = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 1, Name = "Area X" };

        areaRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.Area, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        var ex = await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        Assert.Equal("Area already exists.", ex.Message);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        var entity = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 5, Name = "R5", Description = "D5" };

        areaRepositoryMock
            .Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(5);

        Assert.NotNull(result);
        Assert.Equal(5, result!.Id);
        Assert.Equal("R5", result.Name);
        Assert.Equal("D5", result.Description);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        areaRepositoryMock
            .Setup(r => r.GetByIdAsync(999))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.Area?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(999));
        Assert.Equal("Area not found.", ex.Message);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        areaRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.Area?)null);

        var dto = new AreaUpdateDto { Name = "New", Description = "NewDesc" };

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Area not found.", ex.Message);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateExists_ThrowsInvalidOperationException()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        var existing = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 10, Name = "Old", Description = "OldDesc", UpdatedAt = DateTime.UtcNow.AddDays(-1) };
        var duplicate = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 11, Name = "New" };
        var dto = new AreaUpdateDto { Name = "New", Description = "NewDesc" };

        areaRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        areaRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.Area, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Area with this name already exists.", ex.Message);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_UpdatesAndReturnsDtoWithUpdatedAtSet()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        var existing = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 10, Name = "Old", Description = "OldDesc", UpdatedAt = DateTime.UtcNow.AddDays(-1) };
        var dto = new AreaUpdateDto { Name = "New", Description = "NewDesc" };

        areaRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        areaRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ShinseiTraceabilitySystemApi.Domain.Entites.Area, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.Area?)null);

        areaRepositoryMock
            .Setup(r => r.UpdateAsync(It.Is<ShinseiTraceabilitySystemApi.Domain.Entites.Area>(x =>
                x.Id == 10 &&
                x.Name == "New" &&
                x.Description == "NewDesc" &&
                x.UpdatedAt != default)))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.Area r) => r);

        var before = DateTime.UtcNow;
        var result = await sut.UpdateAsync(10, dto);
        var after = DateTime.UtcNow;

        Assert.NotNull(result);
        Assert.Equal(10, result!.Id);
        Assert.Equal("New", result.Name);
        Assert.Equal("NewDesc", result.Description);
        Assert.NotNull(result.UpdatedAt);
        Assert.InRange(result.UpdatedAt!.Value, before.AddSeconds(-1), after.AddSeconds(1));

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        areaRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((ShinseiTraceabilitySystemApi.Domain.Entites.Area?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(10));
        Assert.Equal("Area not found.", ex.Message);

        areaRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenValid_Deletes()
    {
        var areaRepositoryMock = new Mock<IAreaRepository>(MockBehavior.Strict);
        var sut = CreateSut(areaRepositoryMock);

        var existing = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 10, Name = "Area 10" };

        areaRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        areaRepositoryMock
            .Setup(r => r.DeleteAsync(existing))
            .Returns(Task.CompletedTask);

        await sut.DeleteAsync(10);

        areaRepositoryMock.VerifyAll();
    }
}
