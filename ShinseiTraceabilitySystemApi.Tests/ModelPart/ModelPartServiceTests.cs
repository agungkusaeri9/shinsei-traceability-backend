using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.ModelPartTests;

public class ModelPartServiceTests
{
    private static ModelPartService CreateSut(
        Mock<IModelPartRepository> modelPartRepositoryMock,
        Mock<IModelRepository> modelRepositoryMock,
        Mock<IPartRepository> partRepositoryMock)
    {
        return new ModelPartService(modelPartRepositoryMock.Object, modelRepositoryMock.Object, partRepositoryMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_CreatesAndReturnsDto()
    {
        var modelPartRepositoryMock = new Mock<IModelPartRepository>(MockBehavior.Strict);
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelPartRepositoryMock, modelRepositoryMock, partRepositoryMock);

        var dto = new ModelPartCreateDto { ModelId = 1, PartId = 2, Quantity = 5 };
        var model = new Model { Id = 1, Name = "M1" };
        var part = new Part { Id = 2, Name = "P1", Code = "C1" };
        var savedEntity = new ModelPart { Id = 10, ModelId = 1, PartId = 2, Quantity = 5 };
        var savedEntityWithIncludes = new ModelPart { Id = 10, ModelId = 1, PartId = 2, Quantity = 5, Model = model, Part = part };

        modelRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(model);

        partRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(part);

        modelPartRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ModelPart, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((ModelPart?)null);

        modelPartRepositoryMock.Setup(r => r.AddAsync(It.IsAny<ModelPart>()))
            .ReturnsAsync(savedEntity);

        modelPartRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ModelPart, bool>>>(), "Model,Part"))
            .ReturnsAsync(savedEntityWithIncludes);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal(5, result.Quantity);
        Assert.Equal("M1", result.ModelName);
        Assert.Equal("P1", result.PartName);

        modelPartRepositoryMock.VerifyAll();
        modelRepositoryMock.VerifyAll();
        partRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicate_ThrowsInvalidOperationException()
    {
        var modelPartRepositoryMock = new Mock<IModelPartRepository>(MockBehavior.Strict);
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelPartRepositoryMock, modelRepositoryMock, partRepositoryMock);

        var dto = new ModelPartCreateDto { ModelId = 1, PartId = 2 };
        var model = new Model { Id = 1 };
        var part = new Part { Id = 2 };
        var existing = new ModelPart { Id = 10, ModelId = 1, PartId = 2 };

        modelRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(model);

        partRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(part);

        modelPartRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ModelPart, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAsync(dto));
        Assert.Equal("ModelPart already exists.", ex.Message);
    }

    [Fact]
    public async Task GetByIdAsync_WhenExists_ReturnsDto()
    {
        var modelPartRepositoryMock = new Mock<IModelPartRepository>(MockBehavior.Strict);
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelPartRepositoryMock, modelRepositoryMock, partRepositoryMock);

        var entity = new ModelPart { Id = 10, Model = new Model { Name = "M1" }, Part = new Part { Name = "P1" } };

        modelPartRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ModelPart, bool>>>(), "Model,Part"))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result!.Id);
        Assert.Equal("M1", result.ModelName);
        Assert.Equal("P1", result.PartName);
    }

    [Fact]
    public async Task UpdateAsync_WhenValid_UpdatesAndReturnsDto()
    {
        var modelPartRepositoryMock = new Mock<IModelPartRepository>(MockBehavior.Strict);
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelPartRepositoryMock, modelRepositoryMock, partRepositoryMock);

        var dto = new ModelPartUpdateDto { ModelId = 1, PartId = 2, Quantity = 10 };
        var existing = new ModelPart { Id = 5, ModelId = 1, PartId = 2, Quantity = 5 };
        var model = new Model { Id = 1 };
        var part = new Part { Id = 2 };
        var updated = new ModelPart { Id = 5, ModelId = 1, PartId = 2, Quantity = 10 };
        var updatedWithIncludes = new ModelPart { Id = 5, ModelId = 1, PartId = 2, Quantity = 10, Model = model, Part = part };

        modelRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(model);

        partRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Part, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(part);

        modelPartRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ModelPart, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<ModelPart, bool>> predicate, string includeProperties) =>
            {
                if (includeProperties == "Model,Part") return updatedWithIncludes;
                var func = predicate.Compile();
                if (func(existing)) return existing;
                return null;
            });

        modelPartRepositoryMock.Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(updated);

        var result = await sut.UpdateAsync(5, dto);

        Assert.NotNull(result);
        Assert.Equal(10, result!.Quantity);
    }

    [Fact]
    public async Task DeleteAsync_WhenExists_Deletes()
    {
        var modelPartRepositoryMock = new Mock<IModelPartRepository>(MockBehavior.Strict);
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var sut = CreateSut(modelPartRepositoryMock, modelRepositoryMock, partRepositoryMock);

        var existing = new ModelPart { Id = 5 };

        modelPartRepositoryMock.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<ModelPart, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existing);

        modelPartRepositoryMock.Setup(r => r.DeleteAsync(existing))
            .Returns(Task.CompletedTask);

        var result = await sut.DeleteAsync(5);

        Assert.True(result);
    }
}
