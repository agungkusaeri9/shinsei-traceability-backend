using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.Suppliers;

public class SupplierServiceTests
{
    private static SupplierService CreateSut(Mock<ISupplierRepository> supplierRepositoryMock)
    {
        return new SupplierService(supplierRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var filter = new SupplierFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Supplier>
        {
            new() { Id = 10, Code = "S1", Name = "A1", Phone = "P1" },
            new() { Id = 11, Code = "S2", Name = "A2", Phone = "P2" }
        };
        var repoResult = new PaginatedList<Supplier>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        supplierRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>?>(),
                It.IsAny<Func<IQueryable<Supplier>, IOrderedQueryable<Supplier>>?>(),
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
        Assert.Equal("S1", result.Items[0].Code);
        Assert.Equal("A1", result.Items[0].Name);
        Assert.Equal("P1", result.Items[0].Phone);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var filter = new SupplierFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        supplierRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>?>(),
                It.IsAny<Func<IQueryable<Supplier>, IOrderedQueryable<Supplier>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_PropagatesException()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var filter = new SupplierFilter { Page = 1, Limit = 0 };
        var expected = new ArgumentOutOfRangeException("limit");

        supplierRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>?>(),
                It.IsAny<Func<IQueryable<Supplier>, IOrderedQueryable<Supplier>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.GetAllAsync(filter));
        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_WhenRepositoryReturnsData_ReturnsMappedList()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var filter = new SupplierFilter();
        var entities = new List<Supplier>
        {
            new() { Id = 1, Code = "S1", Name = "Supplier A", Phone = "Phone A" },
            new() { Id = 2, Code = "S2", Name = "Supplier B", Phone = null }
        };

        supplierRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>?>(),
                It.IsAny<Func<IQueryable<Supplier>, IOrderedQueryable<Supplier>>?>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("S1", result[0].Code);
        Assert.Equal("Supplier A", result[0].Name);
        Assert.Equal("Phone A", result[0].Phone);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNoDuplicate_CreatesAndReturnsDto()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var dto = new SupplierCreateDto { Code = "S1", Name = "Supplier X", Phone = "Phone X" };
        var saved = new Supplier { Id = 123, Code = "S1", Name = "Supplier X", Phone = "Phone X" };

        supplierRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Supplier?)null);

        supplierRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Supplier>(x => x.Code == "S1")))
            .ReturnsAsync(saved);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(123, result.Id);
        Assert.Equal("S1", result.Code);
        Assert.Equal("Supplier X", result.Name);
        Assert.Equal("Phone X", result.Phone);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateExists_ThrowsInvalidCastException()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var dto = new SupplierCreateDto { Code = "S1", Name = "Supplier X", Phone = "Phone X" };
        var existing = new Supplier { Id = 1, Code = "S1", Name = "Supplier X", Phone = "Phone X" };

        supplierRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        var ex = await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        Assert.Equal("Supplier already exists.", ex.Message);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenRepositoryThrows_PropagatesException()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var dto = new SupplierCreateDto { Name = "Supplier X" };
        var expected = new Exception("boom");

        supplierRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>>(), It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<Exception>(() => sut.CreateAsync(dto));
        Assert.Equal("boom", ex.Message);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var entity = new Supplier { Id = 10, Code = "S1", Name = "S1" };

        supplierRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("S1", result.Code);
        Assert.Equal("S1", result.Name);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        supplierRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Supplier?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(99));
        Assert.Equal("Supplier not found.", ex.Message);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenFoundAndNoDuplicate_UpdatesAndReturnsDto()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var dto = new SupplierUpdateDto { Code = "S2", Name = "Updated", Phone = "P2" };
        var existing = new Supplier { Id = 10, Code = "S1", Name = "Original", Phone = "P1" };
        var updatedEntity = new Supplier { Id = 10, Code = "S2", Name = "Updated", Phone = "P2", UpdatedAt = DateTime.UtcNow };

        supplierRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        supplierRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Supplier?)null);

        supplierRepositoryMock
            .Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(updatedEntity);

        var result = await sut.UpdateAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal("S2", result.Code);
        Assert.Equal("Updated", result.Name);
        Assert.Equal("P2", result.Phone);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var dto = new SupplierUpdateDto { Name = "Updated" };

        supplierRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((Supplier?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Supplier not found.", ex.Message);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateExists_ThrowsInvalidOperationException()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var dto = new SupplierUpdateDto { Code = "S2", Name = "Duplicate", Phone = "P1" };
        var existing = new Supplier { Id = 10, Code = "S1", Name = "Original", Phone = "P2" };
        var duplicate = new Supplier { Id = 11, Code = "S2", Name = "Duplicate", Phone = "P1" };

        supplierRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        supplierRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Supplier already exists.", ex.Message);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_DeletesAndReturnsTrue()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        var existing = new Supplier { Id = 10, Name = "To Delete" };

        supplierRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        supplierRepositoryMock
            .Setup(r => r.DeleteAsync(existing))
            .Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(10);

        Assert.True(result);

        supplierRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var supplierRepositoryMock = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var sut = CreateSut(supplierRepositoryMock);

        supplierRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Supplier, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Supplier?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(10));
        Assert.Equal("Supplier not found.", ex.Message);

        supplierRepositoryMock.VerifyAll();
    }
}

