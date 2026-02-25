using Moq;
using Microsoft.Extensions.Logging;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.ModelTests;

public class ModelServiceTests
{
    private static ModelService CreateSut(Mock<IModelRepository> modelRepositoryMock, Mock<IPartRepository>? partRepositoryMock = null)
    {
        partRepositoryMock ??= new Mock<IPartRepository>();
        var modelPartRepoMock = new Mock<IModelPartRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        var loggerMock = new Mock<ILogger<ModelService>>();
        
        return new ModelService(
            modelRepositoryMock.Object, 
            partRepositoryMock.Object, 
            modelPartRepoMock.Object, 
            partBatchRepoMock.Object, 
            loggerMock.Object
        );
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var filter = new ModelFilter { Page = 2, Limit = 5, Search = "A" };
        var entities = new List<Model>
        {
            new() { Id = 10, Name = "A1", Description = "D1" },
            new() { Id = 11, Name = "A2", Description = "D2" }
        };
        var repoResult = new PaginatedList<Model>(entities, page: 2, limit: 5, totalPages: 3, total: 12);

        modelRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Model, bool>>?>(),
                It.IsAny<Func<IQueryable<Model>, IOrderedQueryable<Model>>?>(),
                "ModelParts.Part"))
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

        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryThrows_PropagatesException()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var filter = new ModelFilter { Page = 1, Limit = 10, Search = null };
        var expected = new InvalidOperationException("repo failed");

        modelRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Model, bool>>?>(),
                It.IsAny<Func<IQueryable<Model>, IOrderedQueryable<Model>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetAllAsync(filter));
        Assert.Equal("repo failed", ex.Message);
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllAsync_WhenPaginationLimitIsInvalid_PropagatesException()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var filter = new ModelFilter { Page = 1, Limit = 0 };
        var expected = new ArgumentOutOfRangeException("limit");

        modelRepositoryMock
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Model, bool>>?>(),
                It.IsAny<Func<IQueryable<Model>, IOrderedQueryable<Model>>?>(),
                It.IsAny<string>()))
            .ThrowsAsync(expected);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.GetAllAsync(filter));
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNameIsUnique_CreatesAndReturnsDto()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var dto = new ModelCreateDto { Name = "NewModel", Description = "Desc", CustomerId = 1 };
        var createdEntity = new Model { Id = 100, Name = "NewModel", Description = "Desc", CustomerId = 1 };

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Model?)null);

        modelRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Model>(m => m.Name == "NewModel" && m.CustomerId == 1)))
            .ReturnsAsync(createdEntity);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(100, result.Id);
        Assert.Equal("NewModel", result.Name);
        Assert.Equal(1, result.CustomerId);
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenNameExists_ThrowsException()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var dto = new ModelCreateDto { Name = "Existing", Description = "Desc" };
        var existing = new Model { Id = 50, Name = "Existing" };

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenPartsProvided_ValidatesAndAddsParts()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock, partRepositoryMock);

        var dto = new ModelCreateDto 
        { 
            Name = "NewModel", 
            Parts = new List<ModelPartRequestDto> 
            { 
                new() { PartId = 1, Quantity = 5, JetNumber = 1 },
                new() { PartId = 2, Quantity = 3, JetNumber = 2 }
            } 
        };
        
        var existingParts = new List<Part>
        {
            new() { Id = 1, Name = "P1" },
            new() { Id = 2, Name = "P2" }
        };

        var createdEntity = new Model { Id = 100, Name = "NewModel" };
        var reFetchedEntity = new Model 
        { 
            Id = 100, 
            Name = "NewModel",
            ModelParts = new List<ModelPart>
            {
                new() { PartId = 1, Quantity = 5, JetNumber = 1, Part = existingParts[0] },
                new() { PartId = 2, Quantity = 3, JetNumber = 2, Part = existingParts[1] }
            }
        };

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Model?)null);

        partRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Part, bool>>>(), null, "", false))
            .ReturnsAsync(existingParts);

        modelRepositoryMock
            .Setup(r => r.AddAsync(It.Is<Model>(m => m.ModelParts.Count == 2 && m.ModelParts.Any(mp => mp.PartId == 1 && mp.Quantity == 5))))
            .ReturnsAsync(createdEntity);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts.Part"))
            .ReturnsAsync(reFetchedEntity);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(2, result.Parts.Count);
        modelRepositoryMock.VerifyAll();
        partRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenPartsProvided_UpdatesParts()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock, partRepositoryMock);

        var id = 5;
        var dto = new ModelUpdateDto 
        { 
            Name = "Updated", 
            Parts = new List<ModelPartRequestDto> 
            { 
                new() { PartId = 3, Quantity = 10, JetNumber = 3 } 
            } 
        };
        
        var existing = new Model { Id = 5, Name = "Old", ModelParts = new List<ModelPart> { new() { PartId = 1, Quantity = 1, JetNumber = 1 } } };
        var existingParts = new List<Part> { new() { Id = 3, Name = "P3" } };
        var updated = new Model { Id = 5, Name = "Updated" };
        var reFetchedEntity = new Model
        {
            Id = 5,
            Name = "Updated",
            ModelParts = new List<ModelPart>
            {
                new() { PartId = 3, Quantity = 10, JetNumber = 3, Part = existingParts[0] }
            }
        };

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts"))
            .ReturnsAsync(existing);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), ""))
            .ReturnsAsync((Model?)null);

        partRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Part, bool>>>(), null, "", false))
            .ReturnsAsync(existingParts);

        modelRepositoryMock
            .Setup(r => r.UpdateAsync(It.Is<Model>(m => m.ModelParts.Count == 1 && m.ModelParts.First().PartId == 3 && m.ModelParts.First().Quantity == 10)))
            .ReturnsAsync(updated);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts.Part"))
            .ReturnsAsync(reFetchedEntity);

        var result = await sut.UpdateAsync(id, dto);

        Assert.NotNull(result);
        Assert.Single(result.Parts);
        modelRepositoryMock.VerifyAll();
        partRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenExists_ReturnsDto()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var entity = new Model 
        { 
            Id = 10, 
            Name = "M1", 
            ModelParts = new List<ModelPart> 
            { 
                new() { PartId = 1, Quantity = 5, JetNumber = 1, Part = new Part { Id = 1, Name = "P1" } } 
            } 
        };
        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts.Part,Customer"))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("M1", result.Name);
        Assert.Single(result.Parts);
        Assert.Equal("P1", result.Parts[0].Name);
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotExists_ThrowsKeyNotFoundException()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts.Part"))
            .ReturnsAsync((Model?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetByIdAsync(999));
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenValidAndNoDuplicate_UpdatesAndReturnsDto()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var id = 5;
        var dto = new ModelUpdateDto { Name = "Updated", Description = "Desc", CustomerId = 2 };
        var existing = new Model { Id = 5, Name = "Old", CustomerId = 1 };
        var updated = new Model { Id = 5, Name = "Updated", Description = "Desc", CustomerId = 2 };
        var reFetchedEntity = new Model
        {
            Id = 5,
            Name = "Updated",
            Description = "Desc",
            CustomerId = 2,
            ModelParts = new List<ModelPart>()
        };

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts"))
            .ReturnsAsync(existing);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), ""))
            .ReturnsAsync((Model?)null);

        modelRepositoryMock
            .Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(updated);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts.Part,Customer"))
            .ReturnsAsync(reFetchedEntity);

        var result = await sut.UpdateAsync(id, dto);

        Assert.NotNull(result);
        Assert.Equal("Updated", result.Name);
        Assert.Equal("Desc", result.Description);
        Assert.Equal(2, result.CustomerId);
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenDuplicateNameExists_ThrowsInvalidOperationException()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var id = 5;
        var dto = new ModelUpdateDto { Name = "DuplicateName" };
        var existing = new Model { Id = 5, Name = "OldName" };
        var duplicate = new Model { Id = 6, Name = "DuplicateName" };

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts"))
            .ReturnsAsync(existing);
        
        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), ""))
            .ReturnsAsync(duplicate);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.UpdateAsync(id, dto));
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "ModelParts"))
            .ReturnsAsync((Model?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.UpdateAsync(999, new ModelUpdateDto()));
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenExists_DeletesAndReturnsTrue()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var entity = new Model { Id = 10 };
        
        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(entity);
            
        modelRepositoryMock.Setup(r => r.DeleteAsync(entity)).Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(10);

        Assert.True(result);
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotExists_ThrowsKeyNotFoundException()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Model?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.DeleteAsync(999));
        modelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetAllWithoutPagination_ReturnsList()
    {
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelRepositoryMock);

        var filter = new ModelFilter { Search = "A" };
        var entities = new List<Model>
        {
            new() { Id = 1, Name = "A1" },
            new() { Id = 2, Name = "A2" }
        };

        modelRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<Model, bool>>?>(),
                It.IsAny<Func<IQueryable<Model>, IOrderedQueryable<Model>>?>(),
                "ModelParts.Part",
                false))
            .ReturnsAsync(entities);

        var result = await sut.GetAllWithoutPagination(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        modelRepositoryMock.VerifyAll();
    }
}
