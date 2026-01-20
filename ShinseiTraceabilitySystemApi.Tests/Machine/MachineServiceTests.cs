using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.MachineTests;

public class MachineServiceTests
{
    private static MachineService CreateSut(Mock<IMachineRepository> machineRepositoryMock)
    {
        return new MachineService(machineRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var filter = new MachineFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Machine>
        {
            new() { Id = 10, Name = "A1", Description = "D1" },
            new() { Id = 11, Name = "A2", Description = "D2" }
        };
        var repoResult = new PaginatedList<Machine>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        machineRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Machine, bool>>?>(),
                It.IsAny<Func<IQueryable<Machine>, IOrderedQueryable<Machine>>?>(),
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

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var filter = new MachineFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        machineRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Machine, bool>>?>(),
                It.IsAny<Func<IQueryable<Machine>, IOrderedQueryable<Machine>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_PropagatesException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var filter = new MachineFilter { Page = 1, Limit = 0 };
        var expected = new ArgumentOutOfRangeException("limit");

        machineRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Machine, bool>>?>(),
                It.IsAny<Func<IQueryable<Machine>, IOrderedQueryable<Machine>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.GetAllAsync(filter));
        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_WhenRepositoryReturnsData_ReturnsMappedList()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var filter = new MachineFilter();
        var entities = new List<Machine>
        {
            new() { Id = 1, Name = "Machine A", Description = "Desc A" },
            new() { Id = 2, Name = "Machine B", Description = null }
        };

        machineRepositoryMock
            .Setup(r => r.GetAllAsync(
                    It.IsAny<Expression<Func<Machine, bool>>?>(),
                    It.IsAny<Func<IQueryable<Machine>, IOrderedQueryable<Machine>>?>(),
                    It.IsAny<string>(),
                    It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("Machine A", result[0].Name);
        Assert.Equal("Desc A", result[0].Description);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNoDuplicate_CreatesAndReturnsDto()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var dto = new MachineCreateDto { Name = "Machine X", Description = "Desc" };
        var saved = new Machine { Id = 123, Name = "Machine X", Description = "Desc" };

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Machine?)null);

        machineRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Machine>(x => x.Name == "Machine X" && x.Description == "Desc")))
            .ReturnsAsync(saved);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(123, result.Id);
        Assert.Equal("Machine X", result.Name);
        Assert.Equal("Desc", result.Description);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateExists_ThrowsInvalidCastException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var dto = new MachineCreateDto { Name = "Machine X", Description = "Desc" };
        var existing = new Machine { Id = 1, Name = "Machine X" };

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        var ex = await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        Assert.Equal("Machine already exists.", ex.Message);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenRepositoryThrows_PropagatesException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var dto = new MachineCreateDto { Name = "Machine X" };
        var expected = new Exception("boom");

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<Exception>(() => sut.CreateAsync(dto));
        Assert.Equal("boom", ex.Message);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var entity = new Machine { Id = 5, Name = "R5", Description = "D5" };

        machineRepositoryMock
            .Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(5);

        Assert.NotNull(result);
        Assert.Equal(5, result!.Id);
        Assert.Equal("R5", result.Name);
        Assert.Equal("D5", result.Description);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        machineRepositoryMock
            .Setup(r => r.GetByIdAsync(999))
            .ReturnsAsync((Machine?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(999));
        Assert.Equal("Machine not found.", ex.Message);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        machineRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((Machine?)null);

        var dto = new MachineUpdateDto { Name = "New", Description = "NewDesc" };

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Machine not found.", ex.Message);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateExists_ThrowsInvalidOperationException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var existing = new Machine { Id = 10, Name = "Old", Description = "OldDesc", UpdatedAt = DateTime.UtcNow.AddDays(-1) };
        var duplicate = new Machine { Id = 11, Name = "New" };
        var dto = new MachineUpdateDto { Name = "New", Description = "NewDesc" };

        machineRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Machine with this name already exists.", ex.Message);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_UpdatesAndReturnsDtoWithUpdatedAtSet()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var existing = new Machine { Id = 10, Name = "Old", Description = "OldDesc", UpdatedAt = DateTime.UtcNow.AddDays(-1) };
        var dto = new MachineUpdateDto { Name = "New", Description = "NewDesc" };

        machineRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Machine?)null);

        machineRepositoryMock
            .Setup(r => r.UpdateAsync(It.Is<Machine>(x =>
                x.Id == 10 &&
                x.Name == "New" &&
                x.Description == "NewDesc" &&
                x.UpdatedAt != default)))
            .ReturnsAsync((Machine r) => r);

        var before = DateTime.UtcNow;
        var result = await sut.UpdateAsync(10, dto);
        var after = DateTime.UtcNow;

        Assert.NotNull(result);
        Assert.Equal(10, result!.Id);
        Assert.Equal("New", result.Name);
        Assert.Equal("NewDesc", result.Description);
        Assert.NotNull(result.UpdatedAt);
        Assert.InRange(result.UpdatedAt!.Value, before.AddSeconds(-1), after.AddSeconds(1));

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenRepositoryThrows_PropagatesException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var existing = new Machine { Id = 10, Name = "Old" };
        var dto = new MachineUpdateDto { Name = "New" };

        machineRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Machine?)null);

        machineRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<Machine>()))
            .ThrowsAsync(new InvalidOperationException("update failed"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("update failed", ex.Message);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Machine?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(10));
        Assert.Equal("Machine not found.", ex.Message);

        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenValid_DeletesAndReturnsTrue()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var existing = new Machine { Id = 10, Name = "Machine 10" };

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        machineRepositoryMock
            .Setup(r => r.DeleteAsync(existing))
            .Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(10);

        Assert.True(result);
        machineRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenRepositoryThrows_PropagatesException()
    {
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var sut = CreateSut(machineRepositoryMock);

        var existing = new Machine { Id = 10, Name = "Machine 10" };

        machineRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Machine, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        machineRepositoryMock
            .Setup(r => r.DeleteAsync(existing))
            .ThrowsAsync(new Exception("delete failed"));

        var ex = await Assert.ThrowsAsync<Exception>(() => sut.DeleteAsync(10));
        Assert.Equal("delete failed", ex.Message);

        machineRepositoryMock.VerifyAll();
    }
}
