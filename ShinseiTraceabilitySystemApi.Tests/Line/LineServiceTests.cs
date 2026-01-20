using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.Lines;

public class LineServiceTests
{
    private static LineService CreateSut(Mock<ILineRepository> lineRepositoryMock)
    {
        return new LineService(lineRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var filter = new LineFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Line>
        {
            new() { Id = 10, Name = "A1", Description = "D1" },
            new() { Id = 11, Name = "A2", Description = "D2" }
        };
        var repoResult = new PaginatedList<Line>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        lineRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>?>(),
                It.IsAny<Func<IQueryable<Line>, IOrderedQueryable<Line>>?>(),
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

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var filter = new LineFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        lineRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>?>(),
                It.IsAny<Func<IQueryable<Line>, IOrderedQueryable<Line>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_PropagatesException()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var filter = new LineFilter { Page = 1, Limit = 0 };
        var expected = new ArgumentOutOfRangeException("limit");

        lineRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>?>(),
                It.IsAny<Func<IQueryable<Line>, IOrderedQueryable<Line>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.GetAllAsync(filter));
        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_WhenRepositoryReturnsData_ReturnsMappedList()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var filter = new LineFilter();
        var entities = new List<Line>
        {
            new() { Id = 1, Name = "Line A", Description = "Desc A" },
            new() { Id = 2, Name = "Line B", Description = null }
        };

        lineRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>?>(),
                It.IsAny<Func<IQueryable<Line>, IOrderedQueryable<Line>>?>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("Line A", result[0].Name);
        Assert.Equal("Desc A", result[0].Description);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNoDuplicate_CreatesAndReturnsDto()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var dto = new LineCreateDto { Name = "Line X", Description = "Desc X" };
        var saved = new Line { Id = 123, Name = "Line X", Description = "Desc X" };

        lineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Line?)null);

        lineRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Line>(x => x.Name == "Line X" && x.Description == "Desc X")))
            .ReturnsAsync(saved);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(123, result.Id);
        Assert.Equal("Line X", result.Name);
        Assert.Equal("Desc X", result.Description);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateExists_ThrowsInvalidCastException()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var dto = new LineCreateDto { Name = "Line X", Description = "Desc X" };
        var existing = new Line { Id = 1, Name = "Line X", Description = "Desc X" };

        lineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        var ex = await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        Assert.Equal("Line already exists.", ex.Message);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenRepositoryThrows_PropagatesException()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var dto = new LineCreateDto { Name = "Line X" };
        var expected = new Exception("boom");

        lineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>>(), It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<Exception>(() => sut.CreateAsync(dto));
        Assert.Equal("boom", ex.Message);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var entity = new Line { Id = 10, Name = "L1" };

        lineRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("L1", result.Name);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        lineRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Line?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(99));
        Assert.Equal("Line not found.", ex.Message);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenFoundAndNoDuplicate_UpdatesAndReturnsDto()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var dto = new LineUpdateDto { Name = "Updated", Description = "D2" };
        var existing = new Line { Id = 10, Name = "Original", Description = "D1" };
        var updatedEntity = new Line { Id = 10, Name = "Updated", Description = "D2", UpdatedAt = DateTime.UtcNow };

        lineRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        lineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Line?)null);

        lineRepositoryMock
            .Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(updatedEntity);

        var result = await sut.UpdateAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal("Updated", result.Name);
        Assert.Equal("D2", result.Description);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var dto = new LineUpdateDto { Name = "Updated" };

        lineRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((Line?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Line not found.", ex.Message);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateExists_ThrowsInvalidOperationException()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var dto = new LineUpdateDto { Name = "Duplicate", Description = "D1" };
        var existing = new Line { Id = 10, Name = "Original", Description = "D2" };
        var duplicate = new Line { Id = 11, Name = "Duplicate", Description = "D1" };

        lineRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        lineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Line with this name already exists.", ex.Message);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_DeletesAndReturnsTrue()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        var existing = new Line { Id = 10, Name = "To Delete" };

        lineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        lineRepositoryMock
            .Setup(r => r.DeleteAsync(existing))
            .Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(10);

        Assert.True(result);

        lineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var sut = CreateSut(lineRepositoryMock);

        lineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Line, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Line?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(10));
        Assert.Equal("Line not found.", ex.Message);

        lineRepositoryMock.VerifyAll();
    }
}

