using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.SubRacks;

public class SubRackServiceTests
{
    private static SubRackService CreateSut(Mock<ISubRackRepository> subRackRepositoryMock, Mock<IRackRepository> rackRepositoryMock)
    {
        return new SubRackService(subRackRepositoryMock.Object, rackRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var subRackRepositoryMock = new Mock<ISubRackRepository>(MockBehavior.Strict);
        var rackRepositoryMock = new Mock<IRackRepository>(MockBehavior.Strict);
        var sut = CreateSut(subRackRepositoryMock, rackRepositoryMock);

        var filter = new SubRackFilter { Page = 1, Limit = 10, Search = "Sub" };
        var entities = new List<SubRack>
        {
            new() { Id = 1, Name = "Sub1", RackId = 1, Rack = new Rack { Id = 1, Name = "Rack1" } },
            new() { Id = 2, Name = "Sub2", RackId = 1, Rack = new Rack { Id = 1, Name = "Rack1" } }
        };
        var repoResult = new PaginatedList<SubRack>(entities, page: 1, limit: 10, totalPages: 1, total: 2);

        subRackRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<SubRack, bool>>?>(),
                It.IsAny<Func<IQueryable<SubRack>, IOrderedQueryable<SubRack>>?>(),
                "Rack"))
            .ReturnsAsync(repoResult);

        var result = await sut.GetAllAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("Sub1", result.Items[0].Name);
        
        subRackRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenRackNotFound_ThrowsKeyNotFoundException()
    {
        var subRackRepositoryMock = new Mock<ISubRackRepository>(MockBehavior.Strict);
        var rackRepositoryMock = new Mock<IRackRepository>(MockBehavior.Strict);
        var sut = CreateSut(subRackRepositoryMock, rackRepositoryMock);

        var dto = new SubRackCreateDto { Name = "NewSub", RackId = 99 };

        rackRepositoryMock
            .Setup(r => r.GetByIdAsync(dto.RackId))
            .ReturnsAsync((Rack?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.CreateAsync(dto));
        
        rackRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNameExists_ThrowsInvalidCastException()
    {
        var subRackRepositoryMock = new Mock<ISubRackRepository>(MockBehavior.Strict);
        var rackRepositoryMock = new Mock<IRackRepository>(MockBehavior.Strict);
        var sut = CreateSut(subRackRepositoryMock, rackRepositoryMock);

        var dto = new SubRackCreateDto { Name = "ExistingSub", RackId = 1 };
        var rack = new Rack { Id = 1, Name = "Rack1" };
        var existingSub = new SubRack { Id = 1, Name = "ExistingSub", RackId = 1 };

        rackRepositoryMock
            .Setup(r => r.GetByIdAsync(dto.RackId))
            .ReturnsAsync(rack);

        subRackRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<SubRack, bool>>>(), ""))
            .ReturnsAsync(existingSub);

        await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        
        rackRepositoryMock.VerifyAll();
        subRackRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ReturnsDto()
    {
        var subRackRepositoryMock = new Mock<ISubRackRepository>(MockBehavior.Strict);
        var rackRepositoryMock = new Mock<IRackRepository>(MockBehavior.Strict);
        var sut = CreateSut(subRackRepositoryMock, rackRepositoryMock);

        var dto = new SubRackCreateDto { Name = "NewSub", RackId = 1 };
        var rack = new Rack { Id = 1, Name = "Rack1" };
        var newSub = new SubRack { Id = 10, Name = "NewSub", RackId = 1 };

        rackRepositoryMock
            .Setup(r => r.GetByIdAsync(dto.RackId))
            .ReturnsAsync(rack);

        subRackRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<SubRack, bool>>>(), ""))
            .ReturnsAsync((SubRack?)null);

        subRackRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<SubRack>()))
            .ReturnsAsync(newSub);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal("NewSub", result.Name);
        Assert.Equal(10, result.Id);
        
        rackRepositoryMock.VerifyAll();
        subRackRepositoryMock.VerifyAll();
    }
}
