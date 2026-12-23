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
    [Fact]
    public async Task UpdateAsync_PreservesExistingPartsAndReturnsThem()
    {
        var repository = new Mock<IProductRepository>(MockBehavior.Strict);
        var sut = CreateSut(repository);
        var part = new ProductPart
        {
            Id = 55, PartId = 9, Quantity = 20, JetNumber = 3, LineId = 4, MachineId = 5,
            Part = new Part { Id = 9, Name = "Part A", Code = "PA" }
        };
        var product = new Product
        {
            Id = 1, Name = "Old", Code = "OLD", ProductParts = new List<ProductPart> { part }
        };
        repository.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Product, bool>>>(), "ProductParts"))
            .ReturnsAsync(product);
        repository.Setup(r => r.UpdateAsync(product))
            .ReturnsAsync((Product p) =>
            {
                Assert.Same(part, Assert.Single(p.ProductParts));
                Assert.Equal(20, part.Quantity);
                Assert.Equal(3, part.JetNumber);
                Assert.Equal(4, part.LineId);
                Assert.Equal(5, part.MachineId);
                return p;
            });
        repository.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Product, bool>>>(),
                "ProductParts.Part,ProductParts.Line,ProductParts.Machine,Customer"))
            .ReturnsAsync(product);

        var result = await sut.UpdateAsync(1, new ProductUpdateDto
        {
            Name = "Updated", Code = "NEW", CustomerId = 7
        });

        Assert.NotNull(result);
        Assert.Equal("Updated", result.Name);
        Assert.Equal("NEW", result.Code);
        Assert.Equal(7, result.CustomerId);
        var resultPart = Assert.Single(result.Parts);
        Assert.Equal(9, resultPart.Id);
        Assert.Equal(55, resultPart.ProductPartId);
        Assert.Equal(20, resultPart.Quantity);
        repository.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_RejectsProductWithPositionsUsedBySmt()
    {
        var repository = new Mock<IProductRepository>(MockBehavior.Strict);
        var product = new Product
        {
            Id = 1, Name = "Product", Code = "P",
            ProductParts = [new ProductPart { Smts = [new ShinseiTraceabilitySystemApi.Domain.Entites.Smt
            {
                UserId = 42, ProductSelect = string.Empty
            }] }]
        };
        repository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);
        repository.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Product, bool>>>()))
            .ReturnsAsync((Expression<Func<Product, bool>> predicate) => predicate.Compile()(product));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateSut(repository).DeleteAsync(1));
        repository.Verify(r => r.DeleteAsync(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_CreatesProductWithoutParts()
    {
        var repository = new Mock<IProductRepository>(MockBehavior.Strict);
        var partRepository = new Mock<IPartRepository>(MockBehavior.Strict);
        var sut = CreateSut(repository, partRepository);
        repository.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Product, bool>>>(), ""))
            .ReturnsAsync((Product?)null);
        repository.Setup(r => r.AddAsync(It.Is<Product>(p =>
                p.Name == "Product A" && p.Code == "A" && p.CustomerId == 7 && !p.ProductParts.Any())))
            .ReturnsAsync((Product p) => { p.Id = 1; return p; });

        var result = await sut.CreateAsync(new ProductCreateDto
        {
            Name = "Product A", Code = "A", CustomerId = 7
        });

        Assert.Equal(1, result.Id);
        Assert.Empty(result.Parts);
        partRepository.VerifyNoOtherCalls();
        repository.VerifyAll();
    }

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
