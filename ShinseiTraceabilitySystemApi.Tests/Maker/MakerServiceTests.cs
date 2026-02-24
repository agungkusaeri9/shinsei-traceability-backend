using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.MakerTests;

public class MakerServiceTests
{
    private static MakerService CreateSut(Mock<IMakerRepository> makerRepositoryMock)
    {
        return new MakerService(makerRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var filter = new MakerFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Maker>
        {
            new() { Id = 10, Code = "M1", Name = "A1", Phone = "P1" },
            new() { Id = 11, Code = "M2", Name = "A2", Phone = "P2" }
        };
        var repoResult = new PaginatedList<Maker>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        makerRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Maker, bool>>?>(),
                It.IsAny<Func<IQueryable<Maker>, IOrderedQueryable<Maker>>?>(),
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
        Assert.Equal("M1", result.Items[0].Code);
        Assert.Equal("A1", result.Items[0].Name);
        Assert.Equal("P1", result.Items[0].Phone);

        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var filter = new MakerFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        makerRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Maker, bool>>?>(),
                It.IsAny<Func<IQueryable<Maker>, IOrderedQueryable<Maker>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_PropagatesException()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var filter = new MakerFilter { Page = 1, Limit = 0 };
        var expected = new ArgumentOutOfRangeException("limit");

        makerRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Maker, bool>>?>(),
                It.IsAny<Func<IQueryable<Maker>, IOrderedQueryable<Maker>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.GetAllAsync(filter));
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNameIsUnique_CreatesAndReturnsDto()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var dto = new MakerCreateDto { Name = "NewMaker", Phone = "123" };
        var createdEntity = new Maker { Id = 100, Name = "NewMaker", Phone = "123" };

        makerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Maker, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Maker?)null);

        makerRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Maker>(m => m.Name == "NewMaker")))
            .ReturnsAsync(createdEntity);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(100, result.Id);
        Assert.Equal("NewMaker", result.Name);
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNameExists_ThrowsException()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var dto = new MakerCreateDto { Name = "Existing", Phone = "123" };
        var existing = new Maker { Id = 50, Name = "Existing", Phone = "123" };

        makerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Maker, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenExists_ReturnsDto()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var entity = new Maker { Id = 10, Name = "M1" };
        makerRepositoryMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("M1", result.Name);
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotExists_ThrowsKeyNotFoundException()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        makerRepositoryMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Maker?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(999));
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenValidAndNoDuplicate_UpdatesAndReturnsDto()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var id = 5;
        var dto = new MakerUpdateDto { Name = "UpdatedName", Phone = "UpdatedPhone" };
        var existing = new Maker { Id = 5, Name = "OldName", Phone = "OldPhone" };
        var updated = new Maker { Id = 5, Name = "UpdatedName", Phone = "UpdatedPhone", UpdatedAt = DateTime.UtcNow };

        makerRepositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
        
        makerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Maker, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Maker?)null); // No duplicate

        makerRepositoryMock
            .Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(updated);

        var result = await sut.UpdateAsync(id, dto);

        Assert.NotNull(result);
        Assert.Equal("UpdatedName", result.Name);
        Assert.Equal("UpdatedPhone", result.Phone);
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateNameExists_ThrowsInvalidOperationException()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var id = 5;
        var dto = new MakerUpdateDto { Name = "DuplicateName", Phone = "DuplicatePhone" };
        var existing = new Maker { Id = 5, Name = "OldName" };
        var duplicate = new Maker { Id = 6, Name = "DuplicateName", Phone = "DuplicatePhone" };

        makerRepositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
        
        makerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Maker, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(id, dto));
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        makerRepositoryMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Maker?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(999, new MakerUpdateDto()));
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenExists_DeletesAndReturnsTrue()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var entity = new Maker { Id = 10 };
        
        makerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Maker, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(entity);
            
        makerRepositoryMock.Setup(r => r.DeleteAsync(entity)).Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(10);

        Assert.True(result);
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotExists_ThrowsKeyNotFoundException()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        makerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Maker, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Maker?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(999));
        makerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_ReturnsList()
    {
        var makerRepositoryMock = new Mock<IMakerRepository>(MockBehavior.Strict);
        var sut = CreateSut(makerRepositoryMock);

        var filter = new MakerFilter { Search = "A" };
        var entities = new List<Maker>
        {
            new() { Id = 1, Name = "A1" },
            new() { Id = 2, Name = "A2" }
        };

        makerRepositoryMock
            .Setup(r => r.GetAllAsync(
                    It.IsAny<Expression<Func<Maker, bool>>?>(),
                    It.IsAny<Func<IQueryable<Maker>, IOrderedQueryable<Maker>>?>(),
                    It.IsAny<string>(),
                    It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.Equal(2, result.Count);
        makerRepositoryMock.VerifyAll();
    }
}
