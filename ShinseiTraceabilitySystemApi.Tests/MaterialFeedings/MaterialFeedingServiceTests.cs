using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;
using Xunit;

namespace ShinseiTraceabilitySystemApi.Tests.MaterialFeedings;

public class MaterialFeedingServiceTests
{
    private static MaterialFeedingService CreateSut(
        Mock<IMaterialFeedingRepository> repo,
        Mock<IPartBatchRepository>? partBatchRepo = null,
        Mock<IOrderRepository>? orderRepo = null,
        Mock<IUserRepository>? userRepo = null,
        Mock<IOrderItemRepository>? orderItemRepo = null,
        AppDbContext? dbContext = null)
    {
        if (dbContext == null)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            dbContext = new AppDbContext(options);
        }

        return new MaterialFeedingService(
            repo.Object,
            partBatchRepo?.Object ?? new Mock<IPartBatchRepository>().Object,
            orderRepo?.Object ?? new Mock<IOrderRepository>().Object,
            orderItemRepo?.Object ?? new Mock<IOrderItemRepository>().Object,
            userRepo?.Object ?? new Mock<IUserRepository>().Object,
            dbContext
        );
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnDto_AndSetPartBatchStatusUsed_WhenValid()
    {
        // Arrange
        var repoMock = new Mock<IMaterialFeedingRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        var orderRepoMock = new Mock<IOrderRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var orderItemRepoMock = new Mock<IOrderItemRepository>();

        var dto = new MaterialFeedingCreateDto
        {
            PartBatchId = 1,
            OrderId = 1,
            WorkerId = 1,
            ProcessedDate = DateTime.Now
        };

        var partBatch = new PartBatch { Id = 1, Status = "AVAILABLE", StkNumber = "STK1" };

        partBatchRepoMock.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        var orderItem = new OrderItem
        {
            Id = 1,
            OrderId = dto.OrderId,
            PartBatchId = dto.PartBatchId
        };

        orderItemRepoMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderItem, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(orderItem);

        // Note: ExistsAsync for PartBatch is removed in CreateAsync, it uses GetByIdsWithLockAsync check.
        // But other checks remain.
        orderRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        userRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(true);

        repoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<MaterialFeeding, bool>>>()))
            .ReturnsAsync(false); // No duplicates

        repoMock.Setup(r => r.AddAsync(It.IsAny<MaterialFeeding>()))
            .ReturnsAsync(new MaterialFeeding
            {
                Id = 1,
                PartBatchId = dto.PartBatchId,
                OrderId = dto.OrderId,
                WorkerId = dto.WorkerId,
                ProcessedDate = dto.ProcessedDate
            });

        var sut = CreateSut(repoMock, partBatchRepoMock, orderRepoMock, userRepoMock, orderItemRepoMock);

        // Act
        var result = await sut.CreateAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(dto.PartBatchId, result.PartBatchId);
        Assert.Equal("Used", partBatch.Status);
        
        // Verify UpdateAsync was called on PartBatchRepo
        partBatchRepoMock.Verify(r => r.UpdateAsync(partBatch), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowInvalidOperationException_WhenPartBatchAlreadyUsed()
    {
        // Arrange
        var repoMock = new Mock<IMaterialFeedingRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        
        var dto = new MaterialFeedingCreateDto { PartBatchId = 1, OrderId = 1, WorkerId = 1 };
        var partBatch = new PartBatch { Id = 1, Status = "Used" };

        partBatchRepoMock.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        var sut = CreateSut(repoMock, partBatchRepoMock);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowInvalidCastException_WhenPartBatchIdExistsInMaterialFeeding()
    {
        // Arrange
        var repoMock = new Mock<IMaterialFeedingRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        var orderRepoMock = new Mock<IOrderRepository>();
        var userRepoMock = new Mock<IUserRepository>();

        var dto = new MaterialFeedingCreateDto { PartBatchId = 1, OrderId = 1, WorkerId = 1 };
        var partBatch = new PartBatch { Id = 1, Status = "AVAILABLE" };

        partBatchRepoMock.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<PartBatch> { partBatch });
        
        orderRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>())).ReturnsAsync(true);
        userRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>())).ReturnsAsync(true);

        // Simulate duplicate MaterialFeeding
        repoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<MaterialFeeding, bool>>>()))
            .ReturnsAsync(true);

        var sut = CreateSut(repoMock, partBatchRepoMock, orderRepoMock, userRepoMock);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCastException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowKeyNotFoundException_WhenPartBatchNotFound()
    {
        // Arrange
        var repoMock = new Mock<IMaterialFeedingRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();

        var dto = new MaterialFeedingCreateDto { PartBatchId = 1 };

        partBatchRepoMock.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<PartBatch>()); // Empty list

        var sut = CreateSut(repoMock, partBatchRepoMock);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.CreateAsync(dto));
    }
}
