using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;
using Xunit;
using System.Collections.Generic;

namespace ShinseiTraceabilitySystemApi.Tests.MaterialFeedings;

public class MaterialFeedingServiceTests
{
    private static MaterialFeedingService CreateSut(
        Mock<IMaterialFeedingRepository> repo,
        Mock<IPartBatchRepository>? partBatchRepo = null,
        Mock<IOrderRepository>? orderRepo = null,
        Mock<IUserRepository>? userRepo = null,
        Mock<IOrderItemRepository>? orderItemRepo = null,
        AppDbContext? dbContext = null,
        Mock<ICurrentUserService>? currentUserService = null,
        Mock<IPartHistoryService>? partHistoryService = null,
        Mock<IGenericRepository<OrderParts>>? orderPartRepo = null)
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
            orderPartRepo?.Object ?? new Mock<IGenericRepository<OrderParts>>().Object,
            dbContext,
            currentUserService?.Object ?? new Mock<ICurrentUserService>().Object,
            partHistoryService?.Object ?? new Mock<IPartHistoryService>().Object
        );
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnDto_AndSetPartBatchStatusUsed_ForAllItems_WhenValid()
    {
        var repoMock = new Mock<IMaterialFeedingRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        var orderRepoMock = new Mock<IOrderRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var orderItemRepoMock = new Mock<IOrderItemRepository>();
        var orderPartRepoMock = new Mock<IGenericRepository<OrderParts>>();
        var partHistoryServiceMock = new Mock<IPartHistoryService>();

        var dto = new MaterialFeedingCreateDto
        {
            OrderId = 1,
            ProcessedDate = DateTime.Now,
            MaterialFeedingItems = new List<MaterialFeedingItemCreateDto>
            {
                new() { PartBatchId = 1 },
                new() { PartBatchId = 2 }
            }
        };

        var partBatch1 = new PartBatch { Id = 1, PartId = 1, Status = "AVAILABLE", StkNumber = "STK1", ExpiredDate = DateTime.Now.AddDays(1) };
        var partBatch2 = new PartBatch { Id = 2, PartId = 2, Status = "AVAILABLE", StkNumber = "STK2", ExpiredDate = DateTime.Now.AddDays(1) };

        partBatchRepoMock.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<PartBatch> { partBatch1, partBatch2 });

        var orderItems = new List<OrderItem>
        {
            new() { Id = 1, OrderId = dto.OrderId, PartBatchId = 1 },
            new() { Id = 2, OrderId = dto.OrderId, PartBatchId = 2 }
        };

        orderItemRepoMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<OrderItem, bool>>>(),
                It.IsAny<Func<IQueryable<OrderItem>, IOrderedQueryable<OrderItem>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(orderItems);

        orderRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        userRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(true);

        repoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<MaterialFeeding, bool>>>()))
            .ReturnsAsync(false);

        repoMock.Setup(r => r.AddAsync(It.IsAny<MaterialFeeding>()))
            .ReturnsAsync(new MaterialFeeding
            {
                Id = 1,
                OrderId = dto.OrderId,
                WorkerId = 1,
                ProcessedDate = dto.ProcessedDate
            });

        repoMock.SetupSequence(r => r.GetByAsync(
                It.IsAny<Expression<Func<MaterialFeeding, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((MaterialFeeding?)null)
            .ReturnsAsync(new MaterialFeeding { Id = 1, OrderId = dto.OrderId, ProcessedDate = dto.ProcessedDate });
        orderPartRepoMock.Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<OrderParts, bool>>>(),
                It.IsAny<Func<IQueryable<OrderParts>, IOrderedQueryable<OrderParts>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([new OrderParts { Id = 1, PartId = 1, OrderId = 1 },
                           new OrderParts { Id = 2, PartId = 2, OrderId = 1 }]);
        partHistoryServiceMock.Setup(r => r.IsWarehouseStockInAsync(It.IsAny<string>())).ReturnsAsync(true);
        partHistoryServiceMock.Setup(r => r.GetLatestByStkNumberAsync(It.IsAny<string>()))
            .ReturnsAsync(new PartHistoryDto { AreaId = 1 });
        partHistoryServiceMock.Setup(r => r.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .ReturnsAsync(new PartHistoryDto());

        var sut = CreateSut(repoMock, partBatchRepoMock, orderRepoMock, userRepoMock, orderItemRepoMock,
            partHistoryService: partHistoryServiceMock, orderPartRepo: orderPartRepoMock);

        var result = await sut.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(dto.OrderId, result.OrderId);
        Assert.Equal("Used", partBatch1.Status);
        Assert.Equal("Used", partBatch2.Status);
        partBatchRepoMock.Verify(r => r.UpdateAsync(partBatch1), Times.Once);
        partBatchRepoMock.Verify(r => r.UpdateAsync(partBatch2), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowInvalidOperationException_WhenPartBatchAlreadyUsed()
    {
        var repoMock = new Mock<IMaterialFeedingRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        var orderRepoMock = new Mock<IOrderRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var orderItemRepoMock = new Mock<IOrderItemRepository>();

        var dto = new MaterialFeedingCreateDto
        {
            OrderId = 1,
            ProcessedDate = DateTime.Now,
            MaterialFeedingItems = new List<MaterialFeedingItemCreateDto>
            {
                new() { PartBatchId = 1 }
            }
        };

        var partBatch = new PartBatch { Id = 1, Status = "Used", ExpiredDate = DateTime.Now.AddDays(1) };

        partBatchRepoMock.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        var orderItems = new List<OrderItem>
        {
            new() { Id = 1, OrderId = dto.OrderId, PartBatchId = 1 }
        };

        orderItemRepoMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<OrderItem, bool>>>(),
                It.IsAny<Func<IQueryable<OrderItem>, IOrderedQueryable<OrderItem>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(orderItems);

        orderRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        userRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(true);

        repoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<MaterialFeeding, bool>>>()))
            .ReturnsAsync(false);

        var sut = CreateSut(repoMock, partBatchRepoMock, orderRepoMock, userRepoMock, orderItemRepoMock);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowInvalidOperationException_WhenItemsDoNotMatchOrderItems()
    {
        var repoMock = new Mock<IMaterialFeedingRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        var orderRepoMock = new Mock<IOrderRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var orderItemRepoMock = new Mock<IOrderItemRepository>();

        var dto = new MaterialFeedingCreateDto
        {
            OrderId = 1,
            ProcessedDate = DateTime.Now,
            MaterialFeedingItems = new List<MaterialFeedingItemCreateDto>
            {
                new() { PartBatchId = 1 }
            }
        };

        var partBatch = new PartBatch { Id = 1, Status = "AVAILABLE", ExpiredDate = DateTime.Now.AddDays(1) };

        partBatchRepoMock.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        var orderItems = new List<OrderItem>
        {
            new() { Id = 1, OrderId = dto.OrderId, PartBatchId = 2 }
        };

        orderItemRepoMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<OrderItem, bool>>>(),
                It.IsAny<Func<IQueryable<OrderItem>, IOrderedQueryable<OrderItem>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(orderItems);

        orderRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        userRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(true);

        repoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<MaterialFeeding, bool>>>()))
            .ReturnsAsync(false);

        var sut = CreateSut(repoMock, partBatchRepoMock, orderRepoMock, userRepoMock, orderItemRepoMock);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowKeyNotFoundException_WhenPartBatchNotFound()
    {
        var repoMock = new Mock<IMaterialFeedingRepository>();
        var partBatchRepoMock = new Mock<IPartBatchRepository>();
        var orderRepoMock = new Mock<IOrderRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var orderItemRepoMock = new Mock<IOrderItemRepository>();

        var dto = new MaterialFeedingCreateDto
        {
            OrderId = 1,
            ProcessedDate = DateTime.Now,
            MaterialFeedingItems = new List<MaterialFeedingItemCreateDto>
            {
                new() { PartBatchId = 1 }
            }
        };

        partBatchRepoMock.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(new List<PartBatch>());

        var orderItems = new List<OrderItem>
        {
            new() { Id = 1, OrderId = dto.OrderId, PartBatchId = 1 }
        };

        orderItemRepoMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<OrderItem, bool>>>(),
                It.IsAny<Func<IQueryable<OrderItem>, IOrderedQueryable<OrderItem>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(orderItems);

        orderRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
            .ReturnsAsync(true);
        userRepoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(true);

        repoMock.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<MaterialFeeding, bool>>>()))
            .ReturnsAsync(false);

        var sut = CreateSut(repoMock, partBatchRepoMock, orderRepoMock, userRepoMock, orderItemRepoMock);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.CreateAsync(dto));
    }
}
