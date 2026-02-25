using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;

namespace ShinseiTraceabilitySystemApi.Tests.SmtPartRegisterTests;

public class SmtPartRegisterServiceTests
{
    private readonly Mock<ISmtPartRegisterRepository> _smtPartRegisterRepositoryMock;
    private readonly Mock<IPartBatchRepository> _partBatchRepositoryMock;
    private readonly SmtPartRegisterService _sut;

    public SmtPartRegisterServiceTests()
    {
        _smtPartRegisterRepositoryMock = new Mock<ISmtPartRegisterRepository>(MockBehavior.Strict);
        _partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);

        _sut = new SmtPartRegisterService(
            _smtPartRegisterRepositoryMock.Object,
            _partBatchRepositoryMock.Object
        );
    }

    [Fact]
    public async Task CreateAsync_WhenPartBatchExists_CreatesAndReturnsDto()
    {
        var dto = new SmtPartRegisterCreateDto
        {
            StkNumber = "STK001",
            CustomerId = 10,
            LineId = 20,
            MachineId = 30,
            ProductId = 40,
            PCBModelFace = 'F'
        };

        var partBatch = new PartBatch
        {
            Id = 1,
            StkNumber = "STK001"
        };

        var saved = new SmtPartRegister
        {
            Id = 5,
            PartBatchId = partBatch.Id,
            CustomerId = dto.CustomerId,
            LineId = dto.LineId,
            MachineId = dto.MachineId,
            ProductId = dto.ProductId,
            PCBModelFace = dto.PCBModelFace,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _partBatchRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<PartBatch, bool>>>(), ""))
            .ReturnsAsync(partBatch);

        _smtPartRegisterRepositoryMock
            .Setup(r => r.AddAsync(It.Is<SmtPartRegister>(x =>
                x.PartBatchId == partBatch.Id &&
                x.CustomerId == dto.CustomerId &&
                x.LineId == dto.LineId)))
            .ReturnsAsync(saved);

        var result = await _sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(5, result.Id);
        Assert.Equal(partBatch.Id, result.PartBatchId);
        Assert.Equal(dto.CustomerId, result.CustomerId);
        Assert.Equal(dto.LineId, result.LineId);

        _partBatchRepositoryMock.VerifyAll();
        _smtPartRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateAsync_WhenPartBatchNotFound_ThrowsKeyNotFoundException()
    {
        var dto = new SmtPartRegisterCreateDto
        {
            StkNumber = "UNKNOWN",
            CustomerId = 10,
            LineId = 20,
            MachineId = 30,
            ProductId = 40,
            PCBModelFace = 'F'
        };

        _partBatchRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<PartBatch, bool>>>(), ""))
            .ReturnsAsync((PartBatch?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateAsync(dto));

        _partBatchRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var entity = new SmtPartRegister
        {
            Id = 10,
            PartBatchId = 1,
            CustomerId = 2,
            LineId = 3,
            MachineId = 4,
            ProductId = 5,
            PCBModelFace = 'F',
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow
        };

        _smtPartRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(entity);

        var result = await _sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(entity.Id, result.Id);
        Assert.Equal(entity.PartBatchId, result.PartBatchId);
        Assert.Equal(entity.CustomerId, result.CustomerId);

        _smtPartRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        _smtPartRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((SmtPartRegister?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetByIdAsync(99));

        _smtPartRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_DeletesEntity()
    {
        var entity = new SmtPartRegister { Id = 7 };

        _smtPartRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(7))
            .ReturnsAsync(entity);

        _smtPartRegisterRepositoryMock
            .Setup(r => r.DeleteAsync(entity))
            .Returns(Task.CompletedTask);

        await _sut.DeleteAsync(7);

        _smtPartRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        _smtPartRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(7))
            .ReturnsAsync((SmtPartRegister?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteAsync(7));

        _smtPartRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetPaginatedAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var filter = new SmtPartRegisterFilter
        {
            Page = 2,
            Limit = 5
        };

        var entities = new List<SmtPartRegister>
        {
            new()
            {
                Id = 1,
                PartBatchId = 10,
                CustomerId = 20,
                LineId = 30,
                MachineId = 40,
                ProductId = 50,
                PCBModelFace = 'F'
            },
            new()
            {
                Id = 2,
                PartBatchId = 11,
                CustomerId = 21,
                LineId = 31,
                MachineId = 41,
                ProductId = 51,
                PCBModelFace = 'B'
            }
        };

        var repoResult = new PaginatedList<SmtPartRegister>(
            entities,
            page: 2,
            limit: 5,
            totalPages: 3,
            total: 12
        );

        _smtPartRegisterRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                null,
                It.IsAny<Func<IQueryable<SmtPartRegister>, IOrderedQueryable<SmtPartRegister>>>(),
                ""))
            .ReturnsAsync(repoResult);

        var result = await _sut.GetPaginatedAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(2, result.Page);
        Assert.Equal(5, result.Limit);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(12, result.Total);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, result.Items[0].Id);
        Assert.Equal(10, result.Items[0].PartBatchId);

        _smtPartRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenFound_UpdatesAndReturnsDto()
    {
        var existing = new SmtPartRegister
        {
            Id = 10,
            PartBatchId = 1,
            CustomerId = 2,
            LineId = 3,
            MachineId = 4,
            ProductId = 5,
            PCBModelFace = 'F',
            CreatedAt = DateTime.UtcNow.AddDays(-3),
            UpdatedAt = DateTime.UtcNow.AddDays(-2)
        };

        var dto = new SmtPartRegisterUpdateDto
        {
            CustomerId = 99,
            LineId = 88
        };

        var updatedEntity = new SmtPartRegister
        {
            Id = 10,
            PartBatchId = 1,
            CustomerId = dto.CustomerId!.Value,
            LineId = dto.LineId!.Value,
            MachineId = existing.MachineId,
            ProductId = existing.ProductId,
            PCBModelFace = existing.PCBModelFace,
            CreatedAt = existing.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        _smtPartRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(existing);

        _smtPartRegisterRepositoryMock
            .Setup(r => r.UpdateAsync(existing))
            .ReturnsAsync(updatedEntity);

        var result = await _sut.UpdateAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal(dto.CustomerId, result.CustomerId);
        Assert.Equal(dto.LineId, result.LineId);

        _smtPartRegisterRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotFound_ThrowsKeyNotFoundException()
    {
        var dto = new SmtPartRegisterUpdateDto
        {
            CustomerId = 99
        };

        _smtPartRegisterRepositoryMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((SmtPartRegister?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.UpdateAsync(10, dto));

        _smtPartRegisterRepositoryMock.VerifyAll();
    }
}

