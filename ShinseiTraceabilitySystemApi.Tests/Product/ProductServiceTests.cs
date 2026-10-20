using Moq;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.ProductTests;

public class ProductServiceTests
{
    private static ProductService CreateSut(Mock<IProductRepository> productRepositoryMock, Mock<IPartRepository>? partRepositoryMock = null)
    {
        partRepositoryMock ??= new Mock<IPartRepository>();
        var productPartRepoMock = new Mock<IProductPartRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        var areaServiceMock = new Mock<ShinseiTraceabilitySystemApi.Application.Interfaces.Services.IAreaService>();
        var loggerMock = new Mock<ILogger<ProductService>>();
        
        return new ProductService(
            productRepositoryMock.Object, 
            partRepositoryMock.Object, 
            productPartRepoMock.Object, 
            partBatchRepoMock.Object, 
            areaServiceMock.Object,
            loggerMock.Object
        );
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var sut = CreateSut(productRepositoryMock);

        var filter = new ProductFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Product>
        {
            new() { Id = 10, Name = "A1", Description = "D1" },
            new() { Id = 11, Name = "A2", Description = "D2" }
        };
        var repoResult = new PaginatedList<Product>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        productRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Product, bool>>?>(),
                It.IsAny<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(),
                "ProductParts.Part,ProductParts.Line,ProductParts.Machine,Customer"))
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

        productRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var sut = CreateSut(productRepositoryMock);

        var filter = new ProductFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        productRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Product, bool>>?>(),
                It.IsAny<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        productRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_UsesDefaultLimit()
    {
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var sut = CreateSut(productRepositoryMock);

        var filter = new ProductFilter { Page = 1, Limit = 0 }; // Should become 10
        var entities = new List<Product>();
        var repoResult = new PaginatedList<Product>(entities, page: 1, limit: 10, totalPages: 0, total: 0);

        productRepositoryMock
             .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                10, // Expect default limit
                It.IsAny<Expression<Func<Product, bool>>?>(),
                It.IsAny<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(),
                It.IsAny<string>()))
            .ReturnsAsync(repoResult);

        var result = await sut.GetAllAsync(filter);
        
        Assert.NotNull(result);
        Assert.Equal(10, result.Limit);
        productRepositoryMock.VerifyAll();
    }
}
