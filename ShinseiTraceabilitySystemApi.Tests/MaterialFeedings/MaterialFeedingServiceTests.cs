using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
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

        orderRepo ??= new Mock<IOrderRepository>();
        orderRepo.Setup(repository => repository.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .Returns<List<int>>(async ids =>
            {
                var orders = new List<Order>();
                foreach (var id in ids.Distinct())
                    orders.Add(await orderRepo.Object.GetByIdAsync(id) ?? new Order { Id = id });
                return orders;
            });

        return new MaterialFeedingService(
            repo.Object,
            partBatchRepo?.Object ?? new Mock<IPartBatchRepository>().Object,
            orderRepo.Object,
            orderItemRepo?.Object ?? new Mock<IOrderItemRepository>().Object,
            userRepo?.Object ?? new Mock<IUserRepository>().Object,
            orderPartRepo?.Object ?? new Mock<IGenericRepository<OrderParts>>().Object,
            dbContext,
            currentUserService?.Object ?? new Mock<ICurrentUserService>().Object,
            partHistoryService?.Object ?? new Mock<IPartHistoryService>().Object
        );
    }

    [Theory]
    [InlineData(20, 30, 100, 45)]
    [InlineData(60, 70, 100, 0)]
    [InlineData(1_500_000_000, 1_500_000_000, 2_000_000_000, 0)]
    public async Task CreateAsync_RecalculatesOnlyNewFeedingItemsWithoutCreatingAssignments(
        int firstQuantity, int secondQuantity, int initialDeficit, int expectedDeficit)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        using var context = new AppDbContext(options);
        context.OrderPartStks.Add(new OrderPartStk { Id = 99, OrderPartId = 99, PartBatchId = 99 });
        await context.SaveChangesAsync();
        var repository = new Mock<IMaterialFeedingRepository>(MockBehavior.Strict);
        var batchRepository = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var orderRepository = new Mock<IOrderRepository>(MockBehavior.Strict);
        var requirementRepository = new Mock<IGenericRepository<OrderParts>>(MockBehavior.Strict);
        var historyService = new Mock<IPartHistoryService>(MockBehavior.Strict);
        var requirement = new OrderParts { Id = 1, OrderId = 1, PartId = 11, PartCount = initialDeficit, Deficit = initialDeficit };
        var order = new Order { Id = 1, OrderParts = [requirement] };
        var batches = new List<PartBatch>
        {
            new() { Id = 1, PartId = 11, Quantity = firstQuantity, Status = "AVAILABLE", StkNumber = "STK-1" },
            new() { Id = 2, PartId = 11, Quantity = secondQuantity, Status = "AVAILABLE", StkNumber = "STK-2" },
            new() { Id = 3, PartId = 11, Quantity = 5, Status = "AVAILABLE", StkNumber = "STK-3" }
        };
        var lockedIds = new List<List<int>>();
        batchRepository.Setup(repo => repo.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .Callback<List<int>>(ids => lockedIds.Add(ids.ToList()))
            .ReturnsAsync((List<int> ids) => batches.Where(batch => ids.Contains(batch.Id)).ToList());
        batchRepository.Setup(repo => repo.UpdateAsync(It.IsAny<PartBatch>()))
            .ReturnsAsync((PartBatch batch) => batch);
        orderRepository.Setup(repo => repo.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>())).ReturnsAsync(true);
        orderRepository.Setup(repo => repo.GetByIdAsync(1)).ReturnsAsync(order);
        orderRepository.Setup(repo => repo.UpdateAsync(order)).ReturnsAsync(order);
        requirementRepository.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<OrderParts, bool>>>(),
                It.IsAny<Func<IQueryable<OrderParts>, IOrderedQueryable<OrderParts>>>(),
                It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync([requirement]);
        requirementRepository.Setup(repo => repo.UpdateAsync(requirement)).ReturnsAsync(requirement);
        MaterialFeeding? savedFeeding = null;
        repository.Setup(repo => repo.GetByAsync(
                It.IsAny<Expression<Func<MaterialFeeding, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync((Expression<Func<MaterialFeeding, bool>> predicate, string includes) => savedFeeding);
        repository.Setup(repo => repo.AddAsync(It.IsAny<MaterialFeeding>()))
            .ReturnsAsync((MaterialFeeding feeding) =>
            {
                feeding.Id = 1;
                savedFeeding = feeding;
                return feeding;
            });
        repository.Setup(repo => repo.UpdateAsync(It.IsAny<MaterialFeeding>()))
            .ReturnsAsync((MaterialFeeding feeding) => feeding);
        historyService.Setup(service => service.IsWarehouseStockInAsync(It.IsAny<string>())).ReturnsAsync(true);
        historyService.Setup(service => service.GetLatestByStkNumberAsync(It.IsAny<string>()))
            .ReturnsAsync(new PartHistoryDto { AreaId = 2 });
        historyService.Setup(service => service.CreatePartHistory(It.IsAny<PartHistoryCreateDto>()))
            .ReturnsAsync(new PartHistoryDto());
        var service = CreateSut(repository, batchRepository, orderRepository, dbContext: context,
            partHistoryService: historyService, orderPartRepo: requirementRepository);
        var request = new MaterialFeedingCreateDto
        {
            OrderId = 1, ProcessedDate = DateTime.UtcNow,
            MaterialFeedingItems = [new() { PartBatchId = 1 }, new() { PartBatchId = 1 }, new() { PartBatchId = 2 }]
        };

        await service.CreateAsync(request);
        Assert.Equal((int)Math.Max(0L, initialDeficit - (long)firstQuantity - secondQuantity), requirement.Deficit);
        request.MaterialFeedingItems.Add(new MaterialFeedingItemCreateDto { PartBatchId = 3 });
        request.MaterialFeedingItems.Add(new MaterialFeedingItemCreateDto { PartBatchId = 3 });
        await service.CreateAsync(request);
        var response = await service.CreateAsync(request);

        Assert.Equal(expectedDeficit, requirement.Deficit);
        Assert.Equal(initialDeficit, requirement.PartCount);
        Assert.Equal(expectedDeficit == 0 ? OrderStatus.MaterialFeeding : OrderStatus.Partial, order.Status);
        Assert.Empty(requirement.OrderPartStks);
        Assert.Equal(99, Assert.Single(await context.OrderPartStks.ToListAsync()).Id);
        Assert.Equal(new[] { 1, 2, 3 }, response.MaterialFeedingItems.Select(item => item.PartBatchId));
        Assert.All(batches, batch => Assert.Equal("Used", batch.Status));
        Assert.Equal((long)initialDeficit - expectedDeficit, response.MaterialFeedingItems.Sum(item => (long)item.Quantity));
        foreach (var batch in batches)
        {
            var item = Assert.Single(savedFeeding!.MaterialFeedingItems, item => item.PartBatchId == batch.Id);
            Assert.Equal(batch.Quantity, item.AllocatedQuantity + item.Surplus);
        }
        Assert.Collection(lockedIds,
            ids => Assert.Equal(new[] { 1, 2 }, ids),
            ids => Assert.Equal(new[] { 3 }, ids));
        historyService.Verify(service => service.CreatePartHistory(It.Is<PartHistoryCreateDto>(history =>
            history.AreaId == 2 && history.Action == PartBatchHistoryAction.StockOut)), Times.Exactly(3));
        requirementRepository.Verify(repo => repo.UpdateAsync(requirement), Times.Exactly(2));
        orderRepository.Verify(repo => repo.UpdateAsync(order), Times.Exactly(2));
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

        var partBatch1 = new PartBatch { Id = 1, PartId = 1, Quantity = 100, Status = "AVAILABLE", StkNumber = "STK1", ExpiredDate = DateTime.Now.AddDays(1) };
        var partBatch2 = new PartBatch { Id = 2, PartId = 2, Quantity = 100, Status = "AVAILABLE", StkNumber = "STK2", ExpiredDate = DateTime.Now.AddDays(1) };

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
