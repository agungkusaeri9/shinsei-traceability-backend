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
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;

namespace ShinseiTraceabilitySystemApi.Tests.Orders;

public class OrderServiceTests
{
    private static OrderService CreateSut(
        Mock<IOrderRepository> orderRepositoryMock,
        Mock<ILineRepository>? lineRepositoryMock = null,
        Mock<IMachineRepository>? machineRepositoryMock = null,
        Mock<ICustomerRepository>? customerRepositoryMock = null,
        Mock<IModelRepository>? modelRepositoryMock = null,
        Mock<IPartRepository>? partRepositoryMock = null,
        Mock<IModelPartRepository>? modelPartRepositoryMock = null,
        Mock<IPCBModelRepository>? pcbModelRepositoryMock = null,
        Mock<IPartBatchRepository>? partBatchRepositoryMock = null,
        AppDbContext? dbContext = null)
    {
        lineRepositoryMock ??= new Mock<ILineRepository>();
        machineRepositoryMock ??= new Mock<IMachineRepository>();
        customerRepositoryMock ??= new Mock<ICustomerRepository>();
        modelRepositoryMock ??= new Mock<IModelRepository>();
        partRepositoryMock ??= new Mock<IPartRepository>();
        modelPartRepositoryMock ??= new Mock<IModelPartRepository>();
        pcbModelRepositoryMock ??= new Mock<IPCBModelRepository>();
        partBatchRepositoryMock ??= new Mock<IPartBatchRepository>();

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
            modelRepositoryMock.Object,
            partRepositoryMock.Object,
            modelPartRepositoryMock.Object,
            pcbModelRepositoryMock.Object,
            partBatchRepositoryMock.Object,
            loggerMock.Object,
            dbContext
        );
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
                PONumber = "PO1",
                OrderNumber = "ORD1",
                Customer = new Customer { Id = 1, Name = "C1" },
                PCBModel = new PCBModel { Id = 1, Name = "PCB1" },
                Line = new Line { Id = 1, Name = "L1" },
                Machine = new Machine { Id = 1, Name = "M1" },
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
            PONumber = "PO-X",
            OrderNumber = "ORD-X",
            Customer = new Customer { Id = 1, Name = "Cust" },
            PCBModel = new PCBModel { Id = 1, Name = "PCB" },
            Line = new Line { Id = 1, Name = "Line1" },
            Machine = new Machine { Id = 1, Name = "Machine1" },
            OrderType = "PART"
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), "Customer,Model,Line,Machine,OrderItems,OrderItems.PartBatch,PCBModel,MaterialFeedings"))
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
            PONumber = "PO-Y",
            OrderNumber = "ORD-Y",
            Customer = new Customer { Id = 1, Name = "Cust" },
            PCBModel = new PCBModel { Id = 1, Name = "PCB" },
            Line = new Line { Id = 1, Name = "Line1" },
            Machine = new Machine { Id = 1, Name = "Machine1" },
            OrderType = "PART"
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), "Customer,Model,Line,Machine,OrderItems,OrderItems.PartBatch,PCBModel,MaterialFeedings"))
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

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            null,
            null,
            null,
            pcbModelRepositoryMock,
            partBatchRepositoryMock);

        var dto = new OrderCreateByPartDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-1",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            LineId = 1,
            MachineId = 1,
            OrderItems = new List<OrderItemCreateDto>
            {
                new() { PartBatchId = 100 }
            }
        };

        lineRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.LineId)).ReturnsAsync(true);
        machineRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.MachineId)).ReturnsAsync(true);
        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        pcbModelRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.PCBModelId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber)).ReturnsAsync(false);

        var partBatch = new PartBatch
        {
            Id = 100,
            Status = "AVAILABLE",
            ExpiredDate = DateTime.UtcNow.AddDays(1)
        };

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 100 }))))
            .ReturnsAsync(new List<PartBatch> { partBatch });

        orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) =>
            {
                o.Id = 1;
                return o;
            });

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

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            null,
            null,
            null,
            pcbModelRepositoryMock,
            partBatchRepositoryMock);

        var dto = new OrderUpdateByPartDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-UPDATED",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            LineId = 1,
            MachineId = 1,
            OrderItems = new List<OrderItemCreateDto>
            {
                new() { PartBatchId = 200 }
            }
        };

        lineRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.LineId)).ReturnsAsync(true);
        machineRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.MachineId)).ReturnsAsync(true);
        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        pcbModelRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.PCBModelId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber && x.Id != 10)).ReturnsAsync(false);

        var existingOrder = new Order
        {
            Id = 10,
            PONumber = "PO-OLD",
            OrderNumber = "ORD-OLD",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            LineId = 1,
            MachineId = 1,
            OrderType = "PART",
            OrderItems = new List<OrderItem>(),
            MaterialFeedings = new List<MaterialFeeding>()
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                "OrderItems,MaterialFeedings"))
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
    public async Task CreateByModelAsync_WhenValid_ReservesBatchesAndCreatesOrder()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var modelPartRepositoryMock = new Mock<IModelPartRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            modelRepositoryMock,
            null,
            modelPartRepositoryMock,
            pcbModelRepositoryMock,
            partBatchRepositoryMock);

        var dto = new OrderCreateByModelDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-M-1",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            LineId = 1,
            MachineId = 1,
            ModelId = 99,
            LotQuantity = 2
        };

        lineRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.LineId)).ReturnsAsync(true);
        machineRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.MachineId)).ReturnsAsync(true);
        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        pcbModelRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.PCBModelId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber)).ReturnsAsync(false);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(x => x.Id == dto.ModelId, It.IsAny<string>()))
            .ReturnsAsync(new Model { Id = 99, Name = "Model-X" });

        var modelParts = new List<ModelPart>
        {
            new() { Id = 1, ModelId = 99, PartId = 1, Quantity = 1 }
        };

        modelPartRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ModelPart, bool>>>(),
                It.IsAny<Func<IQueryable<ModelPart>, IOrderedQueryable<ModelPart>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(modelParts);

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

        orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) =>
            {
                o.Id = 50;
                return o;
            });

        var result = await sut.CreateByModelAsync(dto);

        Assert.NotNull(result);
        Assert.Equal(50, result.Id);
        Assert.Equal("MODEL", result.OrderType);
        Assert.Single(result.OrderItems);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        modelRepositoryMock.VerifyAll();
        modelPartRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
        pcbModelRepositoryMock.VerifyAll();
    }

    [Fact]
    public async Task UpdateByModelAsync_WhenValid_UpdatesOrderAndReservesNewBatches()
    {
        var orderRepositoryMock = new Mock<IOrderRepository>(MockBehavior.Strict);
        var lineRepositoryMock = new Mock<ILineRepository>(MockBehavior.Strict);
        var machineRepositoryMock = new Mock<IMachineRepository>(MockBehavior.Strict);
        var customerRepositoryMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var modelRepositoryMock = new Mock<IModelRepository>(MockBehavior.Strict);
        var modelPartRepositoryMock = new Mock<IModelPartRepository>(MockBehavior.Strict);
        var partBatchRepositoryMock = new Mock<IPartBatchRepository>(MockBehavior.Strict);
        var pcbModelRepositoryMock = new Mock<IPCBModelRepository>(MockBehavior.Strict);

        var sut = CreateSut(
            orderRepositoryMock,
            lineRepositoryMock,
            machineRepositoryMock,
            customerRepositoryMock,
            modelRepositoryMock,
            null,
            modelPartRepositoryMock,
            pcbModelRepositoryMock,
            partBatchRepositoryMock);

        var dto = new OrderUpdateByModelDto
        {
            PONumber = "PO-1",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            OrderNumber = "ORD-M-UPDATED",
            LotNumber = "LOT-1",
            Date = DateTime.UtcNow.Date,
            LineId = 1,
            MachineId = 1,
            ModelId = 99,
            LotQuantity = 2
        };

        lineRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.LineId)).ReturnsAsync(true);
        machineRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.MachineId)).ReturnsAsync(true);
        customerRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.CustomerId)).ReturnsAsync(true);
        pcbModelRepositoryMock.Setup(r => r.ExistsAsync(x => x.Id == dto.PCBModelId)).ReturnsAsync(true);
        orderRepositoryMock.Setup(r => r.ExistsAsync(x => x.OrderNumber == dto.OrderNumber && x.Id != 10)).ReturnsAsync(false);

        modelRepositoryMock
            .Setup(r => r.GetByAsync(x => x.Id == dto.ModelId, It.IsAny<string>()))
            .ReturnsAsync(new Model { Id = 99, Name = "Model-X" });

        var existingOrder = new Order
        {
            Id = 10,
            PONumber = "PO-OLD",
            OrderNumber = "ORD-OLD",
            CustomerId = 1,
            PCBModelId = 1,
            PCBModelFace = 'A',
            LineId = 1,
            MachineId = 1,
            ModelId = 99,
            LotQuantity = 1,
            OrderType = "MODEL",
            OrderItems = new List<OrderItem>
            {
                new() { PartBatchId = 1000 }
            },
            MaterialFeedings = new List<MaterialFeeding>()
        };

        orderRepositoryMock
            .Setup(r => r.GetByAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                "OrderItems,MaterialFeedings"))
            .ReturnsAsync(existingOrder);

        var previousBatches = new List<PartBatch>
        {
            new()
            {
                Id = 1000,
                PartId = 1,
                Quantity = 5,
                Status = "RESERVED",
                ExpiredDate = DateTime.UtcNow.AddDays(1),
                StkNumber = "STK-OLD"
            }
        };

        partBatchRepositoryMock
            .Setup(r => r.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 1000 }))))
            .ReturnsAsync(previousBatches);

        var modelParts = new List<ModelPart>
        {
            new() { Id = 1, ModelId = 99, PartId = 1, Quantity = 1 }
        };

        modelPartRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ModelPart, bool>>>(),
                It.IsAny<Func<IQueryable<ModelPart>, IOrderedQueryable<ModelPart>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .ReturnsAsync(modelParts);

        var candidateBatches = new List<PartBatch>
        {
            new()
            {
                Id = 2000,
                PartId = 1,
                Quantity = 5,
                Status = "AVAILABLE",
                ExpiredDate = DateTime.UtcNow.AddDays(1),
                StkNumber = "STK-NEW"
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
            .Setup(r => r.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 2000 }))))
            .ReturnsAsync(candidateBatches);

        orderRepositoryMock
            .Setup(r => r.UpdateAsync(existingOrder))
            .ReturnsAsync((Order o) => o);

        var result = await sut.UpdateByModelAsync(10, dto);

        Assert.NotNull(result);
        Assert.Equal(10, result.Id);
        Assert.Equal("ORD-M-UPDATED", result.OrderNumber);
        Assert.Equal("MODEL", result.OrderType);

        orderRepositoryMock.VerifyAll();
        lineRepositoryMock.VerifyAll();
        machineRepositoryMock.VerifyAll();
        customerRepositoryMock.VerifyAll();
        modelRepositoryMock.VerifyAll();
        modelPartRepositoryMock.VerifyAll();
        partBatchRepositoryMock.VerifyAll();
        pcbModelRepositoryMock.VerifyAll();
    }
}
