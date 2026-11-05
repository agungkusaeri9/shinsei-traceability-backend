using System.Linq.Expressions;
using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using DomainEntites = ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Tests.Orders;

public class OrderServiceTests
{
    private static OrderService CreateSut(
        Mock<IOrderRepository> orderRepositoryMock,
        Mock<ILineRepository>? lineRepositoryMock = null,
        Mock<IMachineRepository>? machineRepositoryMock = null,
        Mock<ICustomerRepository>? customerRepositoryMock = null,
        Mock<IProductRepository>? productRepositoryMock = null,
        Mock<IPartRepository>? partRepositoryMock = null,
        Mock<IProductPartRepository>? productPartRepositoryMock = null,
        Mock<IPCBModelRepository>? pcbModelRepositoryMock = null,
        Mock<IPartBatchRepository>? partBatchRepositoryMock = null,
        Mock<IAreaService>? areaServiceMock = null,
        AppDbContext? dbContext = null,
        Mock<ICurrentUserService>? currentUserServiceMock = null,
        Mock<IOrderLotService>? orderLotServiceMock = null,
        Mock<IGenericRepository<OrderPO>>? orderPORepositoryMock = null)
    {
        lineRepositoryMock ??= new Mock<ILineRepository>();
        machineRepositoryMock ??= new Mock<IMachineRepository>();
        customerRepositoryMock ??= new Mock<ICustomerRepository>();
        productRepositoryMock ??= new Mock<IProductRepository>();
        partRepositoryMock ??= new Mock<IPartRepository>();
        productPartRepositoryMock ??= new Mock<IProductPartRepository>();
        pcbModelRepositoryMock ??= new Mock<IPCBModelRepository>();
        partBatchRepositoryMock ??= new Mock<IPartBatchRepository>();
        areaServiceMock ??= new Mock<IAreaService>();
        areaServiceMock.Setup(x => x.IsWarehouseAreaAsync(It.IsAny<string?>())).ReturnsAsync(true);
        currentUserServiceMock ??= new Mock<ICurrentUserService>();
        orderLotServiceMock ??= new Mock<IOrderLotService>();
        orderPORepositoryMock ??= new Mock<IGenericRepository<OrderPO>>();

        if (dbContext == null)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            dbContext = new AppDbContext(options);
        }

        var loggerMock = new Mock<ILogger<OrderService>>();

        TypeAdapterConfig.GlobalSettings.Scan(typeof(OrderService).Assembly);

        return new OrderService(
            orderRepositoryMock.Object,
            lineRepositoryMock.Object,
            machineRepositoryMock.Object,
            customerRepositoryMock.Object,
            productRepositoryMock.Object,
            partRepositoryMock.Object,
            productPartRepositoryMock.Object,
            pcbModelRepositoryMock.Object,
            partBatchRepositoryMock.Object,
            areaServiceMock.Object,
            loggerMock.Object,
            dbContext,
            currentUserServiceMock.Object,
            orderLotServiceMock.Object,
            orderPORepositoryMock.Object,
            new Mock<IPartHistoryService>().Object
        );
    }

    private static AppDbContext CreateDbContextWithWarehouseHistory(params int[] batchIds)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var dbContext = new AppDbContext(options);

        dbContext.Areas.Add(new DomainEntites.Area { Id = 1, Name = "Warehouse" });

        foreach (var id in batchIds)
        {
            dbContext.PartHistories.Add(new PartHistory
            {
                PartBatchId = id,
                AreaId = 1,
                Action = PartBatchHistoryAction.StockIn,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        dbContext.SaveChanges();
        return dbContext;
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsPagedData_ReturnsMappedPaginatedList()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var sut = CreateSut(orderRepositoryMock);

        var filter = new OrderFilter { Page = 1, Limit = 10, Search = "ORD" };
        var entities = new List<Order>
        {
            new()
            {
                Id = 1,
                OrderPOId = 1,
                OrderPO = new OrderPO { Id = 1, PONumber = "PO1" },
                OrderNumber = "ORD1",
                Customer = new Customer { Id = 1, Name = "C1" },
                PCBModel = new PCBModel { Id = 1, Name = "PCB1" },
                OrderType = "PART"
            }
        };

        var repoResult = new PaginatedList<Order>(entities, page: 1, limit: 10, totalPages: 1, total: 1);

        orderRepositoryMock
            .Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Order, bool>>?>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>?>(),
                It.IsAny<string>()))
            .ReturnsAsync(repoResult);

        var result = await sut.GetAllAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(1, result.Page);
        Assert.Equal(10, result.Limit);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal(1, result.Total);
        Assert.Single(result.Items);
        Assert.Equal("ORD1", result.Items[0].OrderNumber);

        orderRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsMappedDto()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var sut = CreateSut(orderRepositoryMock);

        var entity = new Order
        {
            Id = 10,
            OrderPOId = 1,
            OrderPO = new OrderPO { Id = 1, PONumber = "PO-X" },
            OrderNumber = "ORD-X",
            Customer = new Customer { Id = 1, Name = "Cust" },
            PCBModel = new PCBModel { Id = 1, Name = "PCB" },
            OrderType = "PART"
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), "Customer,Product,OrderItems,OrderItems.PartBatch,OrderItems.PartBatch.Part,OrderItems.PartBatch.Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,OrderItems.PartBatch.Maker,OrderItems.PartBatch.Supplier,OrderItems.Line,OrderItems.Machine,MaterialFeedings,OrderLot,OrderPO,OrderParts,OrderParts.Part"))
            .ReturnsAsync(entity);

        var result = await sut.GetByIdAsync(10);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("ORD-X", result.OrderNumber);

        orderRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task GetByOrderNumberAsync_WhenFound_ReturnsMappedDto()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var sut = CreateSut(orderRepositoryMock);

        var entity = new Order
        {
            Id = 20,
            OrderPOId = 1,
            OrderPO = new OrderPO { Id = 1, PONumber = "PO-Y" },
            OrderNumber = "ORD-Y",
            Customer = new Customer { Id = 1, Name = "Cust" },
            PCBModel = new PCBModel { Id = 1, Name = "PCB" },
            OrderType = "PART"
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), "Customer,Product,OrderItems,OrderItems.PartBatch,OrderItems.PartBatch.Part,OrderItems.PartBatch.Part.PartLocations.Location.ParentLocation.ParentLocation.ParentLocation,OrderItems.PartBatch.Maker,OrderItems.PartBatch.Supplier,OrderItems.Line,OrderItems.Machine,MaterialFeedings,OrderLot,OrderPO,OrderParts,OrderParts.Part"))
            .ReturnsAsync(entity);

        var result = await sut.GetByOrderNumberAsync("ORD-Y");

        Assert.NotNull(result);
        Assert.Equal(20, result.Id);
        Assert.Equal("ORD-Y", result.OrderNumber);

        orderRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateByPartAsync_WhenValid_CreatesOrderAndReturnsDto()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var dbContext = CreateDbContextWithWarehouseHistory(100);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            null,
            null,
            null,
            pcbModelRepositoryMock,
            partBatchRepositoryMock,
            dbContext: dbContext,
            orderPORepositoryMock: orderPORepositoryMock);

        var dto = new OrderCreateByPartDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-1",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            OrderItems = new List<OrderItemCreateDto>
            {
                new() { PartBatchId = 100, LineId = 1, MachineId = 1 }
            }
        };

        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber)).ReturnsAsync(false);
        orderPORepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderPO { Id = 1, PONumber = "PO-1" });

        var partBatch = new PartBatch
        {
            Id = 100,
            Status = "AVAILABLE",
            ExpiredDate = DateTime.UtcNow.AddDays(1)
        };

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 100 }))))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        Order? savedOrder = null;

        orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) =>
            {
                o.Id = 1;
                savedOrder = o;
                return o;
            });

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(() => savedOrder!);

        var result = await sut.CreateByPartAsync(dto);

        Assert.NotNull(result);
        Assert.Equal("ORD-1", result.OrderNumber);
        Assert.Equal("PART", result.OrderType);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        pcbModelRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateByPartAsync_WhenValid_UpdatesOrderAndReturnsDto()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var dbContext = CreateDbContextWithWarehouseHistory(200);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            null,
            null,
            null,
            pcbModelRepositoryMock,
            partBatchRepositoryMock,
            dbContext: dbContext,
            orderPORepositoryMock: orderPORepositoryMock);

        var dto = new OrderUpdateByPartDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-UPDATED",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            OrderItems = new List<OrderItemCreateDto>
            {
                new() { PartBatchId = 200, LineId = 1, MachineId = 1 }
            }
        };

        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber && x.Id != 10)).ReturnsAsync(false);
        orderPORepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderPO { Id = 1, PONumber = "PO-1" });

        var existingOrder = new Order
        {
            Id = 10,
            OrderPOId = 1,
            OrderPO = new OrderPO { Id = 1, PONumber = "PO-OLD" },
            OrderNumber = "ORD-OLD",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderType = "PART",
            OrderItems = new List<OrderItem>(),
            MaterialFeedings = new List<MaterialFeeding>()
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existingOrder);

        var partBatch = new PartBatch
        {
            Id = 200,
            Status = "AVAILABLE",
            ExpiredDate = DateTime.UtcNow.AddDays(1)
        };

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 200 }))))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        orderRepositoryMock
            .Setup(r => r.UpdateAsync(existingOrder))
            .ReturnsAsync((Order o) => o);

        var result = await sut.UpdateByPartAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("ORD-UPDATED", result.OrderNumber);
        Assert.Equal("PART", result.OrderType);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        pcbModelRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateByProductAsync_WhenValid_ReservesBatchesAndCreatesOrder()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var productPartRepositoryMock = new Mock<IProductPartRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var dbContext = CreateDbContextWithWarehouseHistory(1000);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            productRepositoryMock,
            null,
            productPartRepositoryMock,
            pcbModelRepositoryMock,
            partBatchRepositoryMock,
            dbContext: dbContext,
            orderPORepositoryMock: orderPORepositoryMock);

        var dto = new OrderCreateByProductDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-M-1",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            ProductId = 99,
            LotQuantity = 2,
            OrderItems = new List<OrderItemCreateByStkDto>
            {
                new() { StkNumber = "STK1", LineId = 1, MachineId = 1 }
            }
        };

        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber)).ReturnsAsync(false);
        orderPORepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderPO { Id = 1, PONumber = "PO-1" });

        productRepositoryMock
            .Setup(r => r.GetByAsync(x => x.Id == dto.ProductId, It.IsAny<string>()))
            .ReturnsAsync(new Product { Id = 99, Name = "Product-X" });

        var productParts = new List<ProductPart>
        {
            new() { Id = 1, ProductId = 99, PartId = 1, Quantity = 1 }
        };

        productPartRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ProductPart, bool>>>(),
                It.IsAny<Func<IQueryable<ProductPart>, IOrderedQueryable<ProductPart>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(productParts);

        var candidateBatches = new List<PartBatch>
        {
            new()
            {
                Id = 1000,
                PartId = 1,
                Quantity = 5,
                Status = "AVAILABLE",
                ExpiredDate = DateTime.UtcNow.AddDays(1),
                StkNumber = "STK1"
            }
        };

        partBatchRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(candidateBatches);

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(candidateBatches);

        Order? savedProductOrder = null;

        orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) =>
            {
                o.Id = 50;
                savedProductOrder = o;
                return o;
            });

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(() => savedProductOrder!);

        var result = await sut.CreateByProductAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(50, result.Id);
        Assert.Equal("PRODUCT", result.OrderType);
        Assert.Single(result.OrderItems);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        productRepositoryMock.VerifyAll();
        productPartRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateByProductAsync_WhenValid_UpdatesOrderAndReservesNewBatches()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var productPartRepositoryMock = new Mock<IProductPartRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var dbContext = CreateDbContextWithWarehouseHistory(1000, 1001);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            productRepositoryMock,
            null,
            productPartRepositoryMock,
            pcbModelRepositoryMock,
            partBatchRepositoryMock,
            dbContext: dbContext,
            orderPORepositoryMock: orderPORepositoryMock);

        var dto = new OrderUpdateByProductDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-M-UPDATED",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            ProductId = 99,
            LotQuantity = 2,
            OrderItems = new List<OrderItemCreateByStkDto>
            {
                new() { StkNumber = "STK1", LineId = 1, MachineId = 1 }
            }
        };

        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber && x.Id != 10)).ReturnsAsync(false);
        orderPORepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<OrderPO, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(new OrderPO { Id = 1, PONumber = "PO-1" });

        productRepositoryMock
            .Setup(r => r.GetByAsync(x => x.Id == dto.ProductId, It.IsAny<string>()))
            .ReturnsAsync(new Product { Id = 99, Name = "Product-X" });

        var existingOrder = new Order
        {
            Id = 10,
            OrderPOId = 1,
            OrderPO = new OrderPO { Id = 1, PONumber = "PO-OLD" },
            OrderNumber = "ORD-OLD",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            ProductId = 99,
            LotQuantity = 1,
            OrderType = "PRODUCT",
            OrderItems = new List<OrderItem>
            {
                new() { PartBatchId = 1000 }
            },
            MaterialFeedings = new List<MaterialFeeding>()
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), It.IsAny<string>()))
            .ReturnsAsync(existingOrder);

        var productParts = new List<ProductPart>
        {
            new() { Id = 1, ProductId = 99, PartId = 1, Quantity = 1 }
        };

        productPartRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ProductPart, bool>>>(),
                It.IsAny<Func<IQueryable<ProductPart>, IOrderedQueryable<ProductPart>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(productParts);

        var candidateBatches = new List<PartBatch>
        {
            new()
            {
                Id = 1000,
                PartId = 1,
                Quantity = 5,
                Status = "AVAILABLE",
                ExpiredDate = DateTime.UtcNow.AddDays(1),
                StkNumber = "STK1"
            },
            new()
            {
                Id = 1001,
                PartId = 1,
                Quantity = 5,
                Status = "AVAILABLE",
                ExpiredDate = DateTime.UtcNow.AddDays(1),
                StkNumber = "STK2"
            }
        };

        partBatchRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(candidateBatches);

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
            .ReturnsAsync(candidateBatches);

        orderRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) => o);

        var result = await sut.UpdateByProductAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("ORD-M-UPDATED", result.OrderNumber);
        Assert.Equal("PRODUCT", result.OrderType);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        productRepositoryMock.VerifyAll();
        productPartRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task CreateByPartRequirementAsync_UsesLotQuantityAsRequirement()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var productRepositoryMock = new Mock<IProductRepository>(MockBehavior.Strict);
        var partRepositoryMock = new Mock<IPartRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var orderLotServiceMock = new Mock<IOrderLotService>(MockBehavior.Strict);
        var orderPORepositoryMock = new Mock<IGenericRepository<OrderPO>>(MockBehavior.Strict);
        var part = new Part { Id = 5, Code = "PART-5", Name = "Part 5", Qty = 50 };
        var orderPO = new OrderPO { Id = 10, PONumber = "PO-1" };
        var orderLot = new OrderLot { Id = 20, LotNumber = "LOT-1" };
        Order? savedOrder = null;

        orderRepositoryMock
            .Setup(repository => repository.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>() ))
            .ReturnsAsync(false);
        customerRepositoryMock
            .Setup(repository => repository.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>() ))
            .ReturnsAsync(true);
        productRepositoryMock
            .Setup(repository => repository.ExistsAsync(It.IsAny<Expression<Func<Product, bool>>>() ))
            .ReturnsAsync(true);
        partRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Part, bool>>>(),
                It.IsAny<Func<IQueryable<Part>, IOrderedQueryable<Part>>>(),
                It.IsAny<string>(),
                false))
            .ReturnsAsync([part]);
        orderLotServiceMock
            .Setup(service => service.ResolveOrderLotIdAsync("LOT-1"))
            .ReturnsAsync(orderLot.Id);
        orderPORepositoryMock
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<OrderPO, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(orderPO);
        orderRepositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order order) =>
            {
                order.Id = 1;
                order.OrderPO = orderPO;
                order.OrderLot = orderLot;
                foreach (var orderPart in order.OrderParts)
                    orderPart.Part = part;
                savedOrder = order;
                return order;
            });
        orderRepositoryMock
            .Setup(repository => repository.GetByAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<string>()))
            .ReturnsAsync(() => savedOrder);
        partBatchRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                false))
            .ReturnsAsync([]);

        var sut = CreateSut(
            orderRepositoryMock,
            customerRepositoryMock: customerRepositoryMock,
            productRepositoryMock: productRepositoryMock,
            partRepositoryMock: partRepositoryMock,
            partBatchRepositoryMock: partBatchRepositoryMock,
            orderLotServiceMock: orderLotServiceMock,
            orderPORepositoryMock: orderPORepositoryMock);

        var result = await sut.CreateByPartRequirementAsync(new OrderCreateByPartRequirementDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            ProductId = 2,
            PCBModelFace = 'A',
            OrderNumber = "ORD-1",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow,
            LotQuantity = 100,
            Parts =
            [
                new OrderPartRequirementCreateDto { PartId = part.Id }
            ]
        });

        var requirement = Assert.Single(savedOrder!.OrderParts);
        Assert.Equal(100, requirement.PartCount);
        Assert.Equal(100, requirement.Deficit);
        Assert.Equal(2, Assert.Single(result.MissingParts).StkCount);
    }

    [Fact]
    public async Task GetByLotNumber_InheritsFirstCompleteRouteForIncompleteRouting()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var orderLotServiceMock = new Mock<IOrderLotService>(MockBehavior.Strict);
        var lot = new OrderLot { Id = 1, LotNumber = "LOT-1" };
        var part = new Part { Id = 1, Code = "PART-1", Name = "Part 1" };
        var product = new Product
        {
            Id = 10,
            Name = "Product 1",
            Code = "PRODUCT-1",
            ProductParts =
            [
                new ProductPart
                {
                    Id = 1,
                    ProductId = 10,
                    PartId = part.Id,
                    Quantity = 1,
                    JetNumber = 12
                }
            ]
        };
        var acceptedBatch = new PartBatch
        {
            Id = 1,
            StkNumber = "STK-ACCEPTED",
            Part = part,
            PartHistories =
            [
                new PartHistory { Id = 1, AreaId = 2, Action = PartBatchHistoryAction.StockOut },
                new PartHistory { Id = 2, AreaId = 3, Action = PartBatchHistoryAction.Acceptance }
            ]
        };
        var movedBatch = new PartBatch
        {
            Id = 2,
            StkNumber = "STK-MOVED",
            Part = part,
            PartHistories =
            [
                new PartHistory { Id = 3, AreaId = 3, Action = PartBatchHistoryAction.Acceptance },
                new PartHistory { Id = 4, AreaId = 3, Action = PartBatchHistoryAction.Register }
            ]
        };
        var partiallyRoutedBatch = new PartBatch
        {
            Id = 3,
            StkNumber = "STK-PARTIAL-ROUTE",
            Part = part,
            PartHistories =
            [
                new PartHistory { Id = 5, AreaId = 3, Action = PartBatchHistoryAction.Acceptance }
            ]
        };
        var line = new Line { Id = 1, Name = "Line 1" };
        var machine = new Machine { Id = 1, Name = "Machine 1" };
        var orderPart = new OrderParts
        {
            Id = 1,
            PartId = part.Id,
            Part = part,
            LineId = line.Id,
            Line = line,
            MachineId = machine.Id,
            Machine = machine,
            OrderPartStks =
            [
                new OrderPartStk { Id = 1, PartBatch = acceptedBatch },
                new OrderPartStk { Id = 2, PartBatch = movedBatch }
            ]
        };
        var partiallyRoutedOrderPart = new OrderParts
        {
            Id = 2,
            PartId = part.Id,
            Part = part,
            LineId = 7,
            MachineId = null,
            OrderPartStks =
            [
                new OrderPartStk { Id = 3, PartBatch = partiallyRoutedBatch }
            ]
        };
        var order = new Order
        {
            Id = 1,
            ProductId = product.Id,
            Product = product,
            OrderLotId = lot.Id,
            OrderLot = lot,
            OrderParts = [orderPart, partiallyRoutedOrderPart]
        };

        orderLotServiceMock
            .Setup(service => service.GetByLotNumberAsync("LOT-1"))
            .ReturnsAsync(lot);
        orderRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                It.Is<string>(includes =>
                    includes.Contains("PartHistories") &&
                    includes.Contains("Product.ProductParts")),
                false))
            .ReturnsAsync([order]);

        var sut = CreateSut(
            orderRepositoryMock,
            orderLotServiceMock: orderLotServiceMock);

        var result = await sut.GetByLotNumber("LOT-1", 10);

        var detail = Assert.Single(result.Details);
        Assert.Equal(12, detail.ZNumber);
        Assert.Equal(line.Id, detail.Line?.Id);
        Assert.Equal(machine.Id, detail.Machine?.Id);
        Assert.Equal(
            ["STK-ACCEPTED", "STK-MOVED", "STK-PARTIAL-ROUTE"],
            detail.StkList);
    }
}
