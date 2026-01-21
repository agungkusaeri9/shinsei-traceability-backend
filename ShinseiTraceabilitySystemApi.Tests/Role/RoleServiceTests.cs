using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.Roles;

public class RoleServiceTests
{
    private static RoleService CreateSut(Mock<IRoleRepository> roleRepositoryMock)
    {
        return new RoleService(roleRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var filter = new RoleFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Role>
        {
            new() { Id = 10, Name = "A1", Description = "D1" },
            new() { Id = 11, Name = "A2", Description = "D2" }
        };
        var repoResult = new PaginatedList<Role>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        roleRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Role, bool>>?>(),
                It.IsAny<Func<IQueryable<Role>, IOrderedQueryable<Role>>?>(),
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

        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var filter = new RoleFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        roleRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Role, bool>>?>(),
                It.IsAny<Func<IQueryable<Role>, IOrderedQueryable<Role>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_PropagatesException()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var filter = new RoleFilter { Page = 1, Limit = 0 };
        var expected = new ArgumentOutOfRangeException("limit");

        roleRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Role, bool>>?>(),
                It.IsAny<Func<IQueryable<Role>, IOrderedQueryable<Role>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.GetAllAsync(filter));
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNameIsUnique_CreatesAndReturnsDto()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var dto = new RoleCreateDto { Name = "NewRole", Description = "Desc" };
        var createdEntity = new Role { Id = 100, Name = "NewRole", Description = "Desc" };

        roleRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Role, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Role?)null);

        roleRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Role>(m => m.Name == "NewRole")))
            .ReturnsAsync(createdEntity);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(100, result.Id);
        Assert.Equal("NewRole", result.Name);
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNameExists_ThrowsException()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var dto = new RoleCreateDto { Name = "Existing", Description = "Desc" };
        var existing = new Role { Id = 50, Name = "Existing", Description = "Desc" };

        roleRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Role, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenExists_ReturnsDto()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var entity = new Role { Id = 10, Name = "R1" };
        roleRepositoryMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("R1", result.Name);
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotExists_ThrowsKeyNotFoundException()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        roleRepositoryMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Role?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(999));
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenValidAndNoDuplicate_UpdatesAndReturnsDto()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var id = 5;
        var dto = new RoleUpdateDto { Name = "UpdatedName", Description = "UpdatedDesc" };
        var existing = new Role { Id = 5, Name = "OldName", Description = "OldDesc" };
        var updated = new Role { Id = 5, Name = "UpdatedName", Description = "UpdatedDesc", UpdatedAt = DateTime.UtcNow };

        roleRepositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);

        roleRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Role, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Role?)null);

        roleRepositoryMock
            .Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(updated);

        var result = await sut.UpdateAsync(id, dto);

        Assert.NotNull(result);
        Assert.Equal("UpdatedName", result.Name);
        Assert.Equal("UpdatedDesc", result.Description);
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateNameExists_ThrowsInvalidOperationException()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var id = 5;
        var dto = new RoleUpdateDto { Name = "DuplicateName", Description = "DuplicateDesc" };
        var existing = new Role { Id = 5, Name = "OldName" };
        var duplicate = new Role { Id = 6, Name = "DuplicateName", Description = "DuplicateDesc" };

        roleRepositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);

        roleRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Role, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(id, dto));
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        roleRepositoryMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Role?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(999, new RoleUpdateDto()));
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenExists_DeletesAndReturnsTrue()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var entity = new Role { Id = 10 };

        roleRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Role, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(entity);

        roleRepositoryMock.Setup(r => r.DeleteAsync(entity)).Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(10);

        Assert.True(result);
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotExists_ThrowsKeyNotFoundException()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        roleRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Role, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Role?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(999));
        roleRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_ReturnsList()
    {
        var roleRepositoryMock = new Mock<IRoleRepository>(MockBehavior.Strict);
        var sut = CreateSut(roleRepositoryMock);

        var filter = new RoleFilter { Search = "A" };
        var entities = new List<Role>
        {
            new() { Id = 1, Name = "A1" },
            new() { Id = 2, Name = "A2" }
        };

        roleRepositoryMock
            .Setup(r => r.GetAllAsync(
                    It.IsAny<Expression<Func<Role, bool>>?>(),
                    It.IsAny<Func<IQueryable<Role>, IOrderedQueryable<Role>>?>(),
                    It.IsAny<string>(),
                    It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.Equal(2, result.Count);
        roleRepositoryMock.VerifyAll();
    }
}

