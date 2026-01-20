using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.Customers;

public class CustomerServiceTests
{
    private static CustomerService CreateSut(Mock<ICustomerRepository> customerRepositoryMock)
    {
        return new CustomerService(customerRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var filter = new CustomerFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Customer>
        {
            new() { Id = 10, Name = "A1", Phone = "P1" },
            new() { Id = 11, Name = "A2", Phone = "P2" }
        };
        var repoResult = new PaginatedList<Customer>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        customerRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>?>(),
                It.IsAny<Func<IQueryable<Customer>, IOrderedQueryable<Customer>>?>(),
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
        Assert.Equal("P1", result.Items[0].Phone);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var filter = new CustomerFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        customerRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>?>(),
                It.IsAny<Func<IQueryable<Customer>, IOrderedQueryable<Customer>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_PropagatesException()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var filter = new CustomerFilter { Page = 1, Limit = 0 };
        var expected = new ArgumentOutOfRangeException("limit");

        customerRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>?>(),
                It.IsAny<Func<IQueryable<Customer>, IOrderedQueryable<Customer>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.GetAllAsync(filter));
        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_WhenRepositoryReturnsData_ReturnsMappedList()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var filter = new CustomerFilter();
        var entities = new List<Customer>
        {
            new() { Id = 1, Name = "Customer A", Phone = "Phone A" },
            new() { Id = 2, Name = "Customer B", Phone = null }
        };

        customerRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>?>(),
                It.IsAny<Func<IQueryable<Customer>, IOrderedQueryable<Customer>>?>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("Customer A", result[0].Name);
        Assert.Equal("Phone A", result[0].Phone);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNoDuplicate_CreatesAndReturnsDto()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var dto = new CustomerCreateDto { Name = "Customer X", Phone = "Phone X" };
        var saved = new Customer { Id = 123, Name = "Customer X", Phone = "Phone X" };

        customerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Customer?)null);

        customerRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Customer>(x => x.Name == "Customer X" && x.Phone == "Phone X")))
            .ReturnsAsync(saved);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(123, result.Id);
        Assert.Equal("Customer X", result.Name);
        Assert.Equal("Phone X", result.Phone);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateExists_ThrowsInvalidCastException()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var dto = new CustomerCreateDto { Name = "Customer X", Phone = "Phone X" };
        var existing = new Customer { Id = 1, Name = "Customer X", Phone = "Phone X" };

        customerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        var ex = await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        Assert.Equal("Customer already exists.", ex.Message);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenRepositoryThrows_PropagatesException()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var dto = new CustomerCreateDto { Name = "Customer X" };
        var expected = new Exception("boom");

        customerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>>(), It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<Exception>(() => sut.CreateAsync(dto));
        Assert.Equal("boom", ex.Message);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var entity = new Customer { Id = 10, Name = "C1" };

        customerRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("C1", result.Name);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        customerRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Customer?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(99));
        Assert.Equal("Customer not found.", ex.Message);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenFoundAndNoDuplicate_UpdatesAndReturnsDto()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var dto = new CustomerUpdateDto { Name = "Updated", Phone = "P2" };
        var existing = new Customer { Id = 10, Name = "Original", Phone = "P1" };
        var updatedEntity = new Customer { Id = 10, Name = "Updated", Phone = "P2", UpdatedAt = DateTime.UtcNow };

        customerRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        customerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Customer?)null);

        customerRepositoryMock
            .Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(updatedEntity);

        var result = await sut.UpdateAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal("Updated", result.Name);
        Assert.Equal("P2", result.Phone);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var dto = new CustomerUpdateDto { Name = "Updated" };

        customerRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((Customer?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Customer not found.", ex.Message);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateExists_ThrowsInvalidOperationException()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var dto = new CustomerUpdateDto { Name = "Duplicate", Phone = "P1" };
        var existing = new Customer { Id = 10, Name = "Original", Phone = "P2" };
        var duplicate = new Customer { Id = 11, Name = "Duplicate", Phone = "P1" };

        customerRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        customerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(duplicate);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(10, dto));
        Assert.Equal("Customer already exists.", ex.Message);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_DeletesAndReturnsTrue()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        var existing = new Customer { Id = 10, Name = "To Delete" };

        customerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        customerRepositoryMock
            .Setup(r => r.DeleteAsync(existing))
            .Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(10);

        Assert.True(result);

        customerRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var sut = CreateSut(customerRepositoryMock);

        customerRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Customer?)null);

        var ex = await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(10));
        Assert.Equal("Customer not found.", ex.Message);

        customerRepositoryMock.VerifyAll();
    }
}
