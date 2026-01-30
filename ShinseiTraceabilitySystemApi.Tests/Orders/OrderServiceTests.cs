using Microsoft.Extensions.Logging;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Linq.Expressions;
using Xunit;

namespace ShinseiTraceabilitySystemApi.Tests.Orders
{
    public class OrderServiceTests
    {
        private static OrderService CreateSut(
            Mock<IOrderRepository> orderRepo,
            Mock<ILineRepository>? lineRepo = null,
            Mock<IMachineRepository>? machineRepo = null,
            Mock<ICustomerRepository>? customerRepo = null,
            Mock<IModelRepository>? modelRepo = null,
            Mock<IPartRepository>? partRepo = null,
            Mock<IModelPartRepository>? modelPartRepo = null,
            Mock<IPCBModelRepository>? pcbModelRepo = null,
            Mock<IPartBatchRepository>? partBatchRepo = null,
            Mock<ILogger<OrderService>>? loggerMock = null,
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

            return new OrderService(
                orderRepo.Object,
                lineRepo?.Object ?? new Mock<ILineRepository>().Object,
                machineRepo?.Object ?? new Mock<IMachineRepository>().Object,
                customerRepo?.Object ?? new Mock<ICustomerRepository>().Object,
                modelRepo?.Object ?? new Mock<IModelRepository>().Object,
                partRepo?.Object ?? new Mock<IPartRepository>().Object,
                modelPartRepo?.Object ?? new Mock<IModelPartRepository>().Object,
                pcbModelRepo?.Object ?? new Mock<IPCBModelRepository>().Object,
                partBatchRepo?.Object ?? new Mock<IPartBatchRepository>().Object,
                loggerMock?.Object ?? new Mock<ILogger<OrderService>>().Object,
                dbContext
            );
        }

        [Fact]
        public async Task CreateByModelAsync_WhenValid_CreatesOrder()
        {
            var mockOrderRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var mockLineRepo = new Mock<ILineRepository>(MockBehavior.Strict);
            var mockMachineRepo = new Mock<IMachineRepository>(MockBehavior.Strict);
            var mockCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
            var mockModelRepo = new Mock<IModelRepository>(MockBehavior.Strict);
            var mockModelPartRepo = new Mock<IModelPartRepository>(MockBehavior.Strict);
            var mockPcbModelRepo = new Mock<IPCBModelRepository>(MockBehavior.Strict);
            var mockPartBatchRepo = new Mock<IPartBatchRepository>(MockBehavior.Strict);
            var mockLogger = new Mock<ILogger<OrderService>>();

            var sut = CreateSut(mockOrderRepo, mockLineRepo, mockMachineRepo, mockCustomerRepo, mockModelRepo, null, mockModelPartRepo, mockPcbModelRepo, mockPartBatchRepo, mockLogger);
            
            var dto = new OrderCreateByModelDto 
            { 
                OrderNumber = "ORD_MODEL", 
                LineId = 1,
                MachineId = 1,
                CustomerId = 1,
                PCBModelId = 1,
                ModelId = 1,
                LotQuantity = 1
            };

            // Validations
            mockOrderRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>())).ReturnsAsync(false);
            mockLineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>())).ReturnsAsync(true);
            mockMachineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Machine, bool>>>())).ReturnsAsync(true);
            mockCustomerRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>())).ReturnsAsync(true);
            mockPcbModelRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<PCBModel, bool>>>())).ReturnsAsync(true);
            mockModelRepo.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "")).ReturnsAsync(new Model { Id = 1 });

            // Model Parts
            mockModelPartRepo.Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<ModelPart, bool>>>(), 
                It.IsAny<Func<IQueryable<ModelPart>, IOrderedQueryable<ModelPart>>>(), 
                "", false))
                .ReturnsAsync(new List<ModelPart> { new ModelPart { PartId = 10, Quantity = 5 } });

            // Candidate Batches (Snapshot Read)
            var batch = new PartBatch { Id = 100, PartId = 10, Quantity = 50, Status = "AVAILABLE", ExpiredDate = DateTime.UtcNow.AddDays(10), StkNumber = "STK1" };
            
            mockPartBatchRepo.Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(), 
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(), 
                "", false))
                .ReturnsAsync(new List<PartBatch> { batch });

            // Locked Batches
            mockPartBatchRepo.Setup(r => r.GetByIdsWithLockAsync(It.Is<List<int>>(ids => ids.Contains(100))))
                .ReturnsAsync(new List<PartBatch> { batch });

            // Order Creation
            mockOrderRepo.Setup(r => r.AddAsync(It.Is<Order>(o => o.OrderNumber == "ORD_MODEL" && o.OrderType == "MODEL")))
                .ReturnsAsync((Order o) => { o.Id = 1; return o; });

            var result = await sut.CreateByModelAsync(dto);

            Assert.Equal("ORD_MODEL", result.OrderNumber);
            Assert.Equal("RESERVED", batch.Status);
        }

        [Fact]
        public async Task GetAllAsync_WhenCalled_ReturnsPaginatedList()
        {
            var mockRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var sut = CreateSut(mockRepo);
            var filter = new OrderFilter { Page = 1, Limit = 10 };
            var entities = new List<Order> { new Order { Id = 1, OrderNumber = "ORD1" } };
            var paged = new PaginatedList<Order>(entities, 1, 10, 1, 1);

            mockRepo.Setup(r => r.GetPagedAsync(
                filter.Page,
                filter.Limit,
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<Func<IQueryable<Order>, IOrderedQueryable<Order>>>(),
                "Customer,Model,Line,Machine,OrderItems,OrderItems.PartBatch,PCBModel"))
                .ReturnsAsync(paged);

            var result = await sut.GetAllAsync(filter);
            Assert.Single(result.Items);
            mockRepo.VerifyAll();
        }

        [Fact]
        public async Task CreateByPartAsync_WhenValid_ReturnsDto()
        {
            var mockOrderRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var mockLineRepo = new Mock<ILineRepository>(MockBehavior.Strict);
            var mockMachineRepo = new Mock<IMachineRepository>(MockBehavior.Strict);
            var mockCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
            var mockPartBatchRepo = new Mock<IPartBatchRepository>(MockBehavior.Strict);
            var mockPcbModelRepo = new Mock<IPCBModelRepository>(MockBehavior.Strict);
            var mockLogger = new Mock<ILogger<OrderService>>();

            var sut = CreateSut(mockOrderRepo, mockLineRepo, mockMachineRepo, mockCustomerRepo, null, null, null, mockPcbModelRepo, mockPartBatchRepo, mockLogger);
            
            var dto = new OrderCreateByPartDto 
            { 
                OrderNumber = "ORD1", 
                PONumber = "PO1", 
                LineId = 1,
                MachineId = 1,
                CustomerId = 1,
                PCBModelId = 1,
                OrderItems = new List<OrderItemCreateDto> { new OrderItemCreateDto { PartBatchId = 1 } }
            };

            // Setup existence checks
            mockOrderRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
                .ReturnsAsync(false); // No duplicate

            mockLineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>())).ReturnsAsync(true);
            mockMachineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Machine, bool>>>())).ReturnsAsync(true);
            mockCustomerRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>())).ReturnsAsync(true);
            mockPcbModelRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<PCBModel, bool>>>())).ReturnsAsync(true);
            
            mockPartBatchRepo.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
                .ReturnsAsync(new List<PartBatch> { new PartBatch { Id = 1, Quantity = 100, Status = "AVAILABLE", ExpiredDate = DateTime.UtcNow.AddDays(1) } });

            mockOrderRepo.Setup(r => r.AddAsync(It.Is<Order>(x => x.OrderNumber == "ORD1" && x.OrderType == "PART")))
                .ReturnsAsync((Order o) => { o.Id = 1; return o; });

            var result = await sut.CreateByPartAsync(dto);
            Assert.Equal("ORD1", result.OrderNumber);
            mockOrderRepo.VerifyAll();
            mockLineRepo.VerifyAll();
            mockMachineRepo.VerifyAll();
            mockCustomerRepo.VerifyAll();
            mockPartBatchRepo.VerifyAll();
        }

        [Fact]
        public async Task CreateByPartAsync_WhenDuplicate_ThrowsException()
        {
            var mockRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var mockLineRepo = new Mock<ILineRepository>(MockBehavior.Strict);
            var mockMachineRepo = new Mock<IMachineRepository>(MockBehavior.Strict);
            var mockCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
            
            var sut = CreateSut(mockRepo, mockLineRepo, mockMachineRepo, mockCustomerRepo);
            var dto = new OrderCreateByPartDto 
            { 
                OrderNumber = "ORD1",
                LineId = 1,
                MachineId = 1,
                CustomerId = 1,
                OrderItems = new List<OrderItemCreateDto>()
            };

            mockRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
                .ReturnsAsync(true);

            mockLineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>())).ReturnsAsync(true);
            mockMachineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Machine, bool>>>())).ReturnsAsync(true);
            mockCustomerRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateByPartAsync(dto));
        }

        [Fact]
        public async Task CreateByPartAsync_WhenMissingParts_LogsErrorAndThrows()
        {
            var mockOrderRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var mockLineRepo = new Mock<ILineRepository>(MockBehavior.Strict);
            var mockMachineRepo = new Mock<IMachineRepository>(MockBehavior.Strict);
            var mockCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
            var mockPartBatchRepo = new Mock<IPartBatchRepository>(MockBehavior.Strict);
            var mockPcbModelRepo = new Mock<IPCBModelRepository>(MockBehavior.Strict);
            var mockLogger = new Mock<ILogger<OrderService>>();

            var sut = CreateSut(mockOrderRepo, mockLineRepo, mockMachineRepo, mockCustomerRepo, null, null, null, mockPcbModelRepo, mockPartBatchRepo, mockLogger);
            
            var dto = new OrderCreateByPartDto 
            { 
                OrderNumber = "ORD1", 
                LineId = 1,
                MachineId = 1,
                CustomerId = 1,
                PCBModelId = 1,
                OrderItems = new List<OrderItemCreateDto> { new OrderItemCreateDto { PartBatchId = 999 } }
            };

            mockOrderRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>())).ReturnsAsync(false);
            mockLineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>())).ReturnsAsync(true);
            mockMachineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Machine, bool>>>())).ReturnsAsync(true);
            mockCustomerRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>())).ReturnsAsync(true);
            mockPcbModelRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<PCBModel, bool>>>())).ReturnsAsync(true);
            
            // Return empty list to simulate missing part
            mockPartBatchRepo.Setup(r => r.GetByIdsWithLockAsync(It.IsAny<List<int>>()))
                .ReturnsAsync(new List<PartBatch>());

            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateByPartAsync(dto));

            // Verify LogError was called
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("CreateByPartAsync failed. Missing or unavailable part batches")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateByModelAsync_WhenModelHasNoParts_LogsErrorAndThrows()
        {
            var mockOrderRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var mockLineRepo = new Mock<ILineRepository>(MockBehavior.Strict);
            var mockMachineRepo = new Mock<IMachineRepository>(MockBehavior.Strict);
            var mockCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
            var mockModelRepo = new Mock<IModelRepository>(MockBehavior.Strict);
            var mockModelPartRepo = new Mock<IModelPartRepository>(MockBehavior.Strict);
            var mockPcbModelRepo = new Mock<IPCBModelRepository>(MockBehavior.Strict);
            var mockLogger = new Mock<ILogger<OrderService>>();

            var sut = CreateSut(mockOrderRepo, mockLineRepo, mockMachineRepo, mockCustomerRepo, mockModelRepo, null, mockModelPartRepo, mockPcbModelRepo, null, mockLogger);
            
            var dto = new OrderCreateByModelDto 
            { 
                OrderNumber = "ORD1", 
                LineId = 1,
                MachineId = 1,
                CustomerId = 1,
                PCBModelId = 1,
                ModelId = 1,
                LotQuantity = 10
            };

            mockOrderRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>())).ReturnsAsync(false);
            mockLineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>())).ReturnsAsync(true);
            mockMachineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Machine, bool>>>())).ReturnsAsync(true);
            mockCustomerRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>())).ReturnsAsync(true);
            mockPcbModelRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<PCBModel, bool>>>())).ReturnsAsync(true);
            mockModelRepo.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Model, bool>>>(), "")).ReturnsAsync(new Model { Id = 1 });
            
            // Return empty list to simulate model having no parts
            mockModelPartRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<ModelPart, bool>>>(), It.IsAny<Func<IQueryable<ModelPart>, IOrderedQueryable<ModelPart>>>(), "", false))
                .ReturnsAsync(new List<ModelPart>());

            await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.CreateByModelAsync(dto));

            // Verify LogError was called
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("CreateByModelAsync failed")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_WhenValid_ReturnsDto()
        {
            var mockRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var sut = CreateSut(mockRepo);
            var dto = new OrderUpdateDto { OrderNumber = "ORD2" };
            var existing = new Order { Id = 1, OrderNumber = "ORD1" };

            mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
            
            mockRepo.Setup(r => r.GetByAsync(It.IsAny<Expression<Func<Order, bool>>>(), ""))
                .ReturnsAsync((Order?)null);

            mockRepo.Setup(r => r.UpdateAsync(It.Is<Order>(x => x.OrderNumber == "ORD2")))
                .ReturnsAsync((Order o) => o);

            var result = await sut.UpdateAsync(1, dto);
            Assert.NotNull(result);
            Assert.Equal("ORD2", result.OrderNumber);
        }

        [Fact]
        public async Task DeleteAsync_WhenFound_ReturnsTrue()
        {
            var mockRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var sut = CreateSut(mockRepo);
            var existing = new Order { Id = 1 };

            mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
            mockRepo.Setup(r => r.DeleteAsync(existing)).Returns(Task.CompletedTask);

            var result = await sut.DeleteAsync(1);
            Assert.True(result);
        }
    }
}
