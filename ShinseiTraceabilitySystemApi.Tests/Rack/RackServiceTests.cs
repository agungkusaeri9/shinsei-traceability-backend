using Microsoft.Extensions.Logging;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.Racks;

public class RackServiceTests
{
    private static RackService CreateSut(Mock<ILocationRepository> locationRepositoryMock)
    {
        return new RackService(locationRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var filter = new RackFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Location>
        {
            new() { Id = 10, Name = "A1", Description = "D1", Level = "RACK" },
            new() { Id = 11, Name = "A2", Description = "D2", Level = "RACK" }
        };
        var repoResult = new PaginatedList<Location>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        locationRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Location, bool>>?>(),
                It.IsAny<Func<IQueryable<Location>, IOrderedQueryable<Location>>?>(),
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

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var filter = new RackFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        locationRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Location, bool>>?>(),
                It.IsAny<Func<IQueryable<Location>, IOrderedQueryable<Location>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_PropagatesException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var filter = new RackFilter { Page = 1, Limit = 0 };
        var expected = new ArgumentOutOfRangeException("limit");

        locationRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Location, bool>>?>(),
                It.IsAny<Func<IQueryable<Location>, IOrderedQueryable<Location>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.GetAllAsync(filter));
        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_WhenRepositoryReturnsData_ReturnsMappedList()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var filter = new RackFilter();
        var entities = new List<Location>
        {
            new() { Id = 1, Name = "Rack A", Description = "Desc A", Level = "RACK" },
            new() { Id = 2, Name = "Rack B", Description = null, Level = "RACK" }
        };

        locationRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<Location, bool>>?>(),
                It.IsAny<Func<IQueryable<Location>, IOrderedQueryable<Location>>?>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("Rack A", result[0].Name);
        Assert.Equal("Desc A", result[0].Description);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNoDuplicate_CreatesAndReturnsDto()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var dto = new RackCreateDto { Name = "Rack X", Description = "Desc" };
        var saved = new Location { Id = 123, Name = "Rack X", Description = "Desc", Level = "RACK" };

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Location?)null);

        locationRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Location>(x => x.Name == "Rack X" && x.Description == "Desc")))
            .ReturnsAsync(saved);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(123, result.Id);
        Assert.Equal("Rack X", result.Name);
        Assert.Equal("Desc", result.Description);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateExists_ThrowsInvalidCastException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var dto = new RackCreateDto { Name = "Rack X", Description = "Desc" };
        var existing = new Location { Id = 1, Name = "Rack X", Level = "RACK" };

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        var ex = await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        Assert.Equal("Rack already exists.", ex.Message);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenRepositoryThrows_PropagatesException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var dto = new RackCreateDto { Name = "Rack X" };
        var expected = new Exception("boom");

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<Exception>(() => sut.CreateAsync(dto));
        Assert.Equal("boom", ex.Message);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var entity = new Location { Id = 5, Name = "R5", Description = "D5", Level = "RACK" };

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), "ChildLocations,Area"))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(5);

        Assert.NotNull(result);
        Assert.Equal(5, result!.Id);
        Assert.Equal("R5", result.Name);
        Assert.Equal("D5", result.Description);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), "ChildLocations,Area"))
            .ReturnsAsync((Location?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(999));
        Assert.Equal("Rack not found.", ex.Message);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        locationRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((Location?)null);

        var dto = new RackUpdateDto { Name = "New", Description = "NewDesc" };

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Rack not found.", ex.Message);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateExists_ThrowsInvalidOperationException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var existing = new Location { Id = 10, Name = "Old", Description = "OldDesc", UpdatedAt = DateTime.UtcNow.AddDays(-1), Level = "RACK" };
        var duplicate = new Location { Id = 11, Name = "New", Level = "RACK" };
        var dto = new RackUpdateDto { Name = "New", Description = "NewDesc" };

        locationRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Rack with this name already exists.", ex.Message);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_UpdatesAndReturnsDtoWithUpdatedAtSet()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var existing = new Location { Id = 10, Name = "Old", Description = "OldDesc", UpdatedAt = DateTime.UtcNow.AddDays(-1), Level = "RACK" };
        var dto = new RackUpdateDto { Name = "New", Description = "NewDesc" };

        locationRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Location?)null);

        locationRepositoryMock
            .Setup(r => r.UpdateAsync(It.Is<Location>(x =>
                x.Id == 10 &&
                x.Name == "New" &&
                x.Description == "NewDesc" &&
                x.UpdatedAt != default)))
            .ReturnsAsync((Location r) => r);

        var before = DateTime.UtcNow;
        var result = await sut.UpdateAsync(10, dto);
        var after = DateTime.UtcNow;

        Assert.NotNull(result);
        Assert.Equal(10, result!.Id);
        Assert.Equal("New", result.Name);
        Assert.Equal("NewDesc", result.Description);
        Assert.NotNull(result.UpdatedAt);
        Assert.InRange(result.UpdatedAt!.Value, before.AddSeconds(-1), after.AddSeconds(1));

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenRepositoryThrows_PropagatesException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var existing = new Location { Id = 10, Name = "Old", Level = "RACK" };
        var dto = new RackUpdateDto { Name = "New" };

        locationRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Location?)null);

        locationRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<Location>()))
            .ThrowsAsync(new InvalidOperationException("update failed"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("update failed", ex.Message);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Location?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(10));
        Assert.Equal("Rack not found.", ex.Message);

        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenValid_DeletesAndReturnsTrue()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var existing = new Location { Id = 10, Name = "Rack 10", Level = "RACK" };

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        locationRepositoryMock
            .Setup(r => r.DeleteAsync(existing))
            .Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(10);

        Assert.True(result);
        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenRepositoryThrows_PropagatesException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var existing = new Location { Id = 10, Name = "Rack 10", Level = "RACK" };

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        locationRepositoryMock
            .Setup(r => r.DeleteAsync(existing))
            .ThrowsAsync(new Exception("delete failed"));

        var ex = await Assert.ThrowsAsync<Exception>(() => sut.DeleteAsync(10));
        Assert.Equal("delete failed", ex.Message);

        locationRepositoryMock.VerifyAll();
    }
}
