using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;
using Xunit;

namespace ShinseiTraceabilitySystemApi.Tests.SubRacks;

public class SubRackServiceTests
{
    private static SubRackService CreateSut(Mock<ILocationRepository> locationRepositoryMock)
    {
        return new SubRackService(locationRepositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var filter = new SubRackFilter { Page = 1, Limit = 10, Search = "Sub" };
        var entities = new List<Location>
        {
            new() { Id = 10, Name = "Sub1", ParentLocationId = 1, ParentLocation = new Location { Id = 1, Name = "Rack1", Level = "RACK" }, Level = "SUBRACK" },
            new() { Id = 11, Name = "Sub2", ParentLocationId = 1, ParentLocation = new Location { Id = 1, Name = "Rack1", Level = "RACK" }, Level = "SUBRACK" }
        };
        var repoResult = new PaginatedList<Location>(entities, page: 1, limit: 10, totalPages: 1, total: 2);

        locationRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Location, bool>>?>(),
                It.IsAny<Func<IQueryable<Location>, IOrderedQueryable<Location>>?>(),
                "ParentLocation,ChildLocations,ChildLocations.PartLocations.Part"))
            .ReturnsAsync(repoResult);

        var result = await sut.GetAllAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("Sub1", result.Items[0].Name);
        
        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenRackNotFound_ThrowsKeyNotFoundException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var dto = new SubRackCreateDto { Name = "NewSub", RackId = 99 };

        locationRepositoryMock
            .Setup(r => r.GetByIdAsync(dto.RackId))
            .ReturnsAsync((Location?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.CreateAsync(dto));
        
        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNameExists_ThrowsInvalidCastException()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var dto = new SubRackCreateDto { Name = "ExistingSub", RackId = 1 };
        var rack = new Location { Id = 1, Name = "Rack1", Level = "RACK" };
        var existingSub = new Location { Id = 10, Name = "ExistingSub", ParentLocationId = 1, Level = "SUBRACK" };

        locationRepositoryMock
            .Setup(r => r.GetByIdAsync(dto.RackId))
            .ReturnsAsync(rack);

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), ""))
            .ReturnsAsync(existingSub);

        await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        
        locationRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ReturnsDto()
    {
        var locationRepositoryMock = new Mock<ILocationRepository>(MockBehavior.Strict);
        var sut = CreateSut(locationRepositoryMock);

        var dto = new SubRackCreateDto { Name = "NewSub", RackId = 1 };
        var rack = new Location { Id = 1, Name = "Rack1", Level = "RACK" };
        var newSub = new Location { Id = 10, Name = "NewSub", ParentLocationId = 1, Level = "SUBRACK" };

        locationRepositoryMock
            .Setup(r => r.GetByIdAsync(dto.RackId))
            .ReturnsAsync(rack);

        locationRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Location, bool>>>(), ""))
            .ReturnsAsync((Location?)null);

        locationRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Location>()))
            .ReturnsAsync(newSub);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal("NewSub", result.Name);
        Assert.Equal(10, result.Id);
        
        locationRepositoryMock.VerifyAll();
    }
}
