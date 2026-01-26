using Microsoft.Extensions.Logging;
using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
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
            Mock<ILogger<OrderService>>? loggerMock = null)
        {
            return new OrderService(
                orderRepo.Object,
                lineRepo?.Object ?? new Mock<ILineRepository>().Object,
                machineRepo?.Object ?? new Mock<IMachineRepository>().Object,
                customerRepo?.Object ?? new Mock<ICustomerRepository>().Object,
                modelRepo?.Object ?? new Mock<IModelRepository>().Object,
                partRepo?.Object ?? new Mock<IPartRepository>().Object,
                modelPartRepo?.Object ?? new Mock<IModelPartRepository>().Object,
                loggerMock?.Object ?? new Mock<ILogger<OrderService>>().Object
            );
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
                "Customer,Model,Line,Machine,OrderItems,OrderItems.Part"))
                .ReturnsAsync(paged);

            var result = await sut.GetAllAsync(filter);
            Assert.Single(result.Items);
            mockRepo.VerifyAll();
        }

        [Fact]
        public async Task CreateAsync_WhenValid_ReturnsDto()
        {
            var mockOrderRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var mockLineRepo = new Mock<ILineRepository>(MockBehavior.Strict);
            var mockMachineRepo = new Mock<IMachineRepository>(MockBehavior.Strict);
            var mockCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
            var mockPartRepo = new Mock<IPartRepository>(MockBehavior.Strict);

            var sut = CreateSut(mockOrderRepo, mockLineRepo, mockMachineRepo, mockCustomerRepo, null, mockPartRepo);
            
            var dto = new OrderCreateByPartDto 
            { 
                OrderNumber = "ORD1", 
                PONumber = "PO1", 
                LineId = 1,
                MachineId = 1,
                CustomerId = 1,
                OrderItems = new List<OrderItemCreateDto> { new OrderItemCreateDto { PartId = 1, Quantity = 10 } }
            };

            // Setup existence checks
            mockOrderRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Order, bool>>>()))
                .ReturnsAsync(false); // No duplicate

            mockLineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Line, bool>>>())).ReturnsAsync(true);
            mockMachineRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Machine, bool>>>())).ReturnsAsync(true);
            mockCustomerRepo.Setup(r => r.ExistsAsync(It.IsAny<Expression<Func<Customer, bool>>>())).ReturnsAsync(true);
            
            mockPartRepo.Setup(r => r.GetAllAsync(
                It.IsAny<Expression<Func<Part, bool>>>(),
                null, "", false))
                .ReturnsAsync(new List<Part> { new Part { Id = 1, QuantityPerUnit = 1 } }); // Set QuantityPerUnit to avoid div by zero

            mockOrderRepo.Setup(r => r.AddAsync(It.Is<Order>(x => x.OrderNumber == "ORD1" && x.OrderType == "part")))
                .ReturnsAsync((Order o) => { o.Id = 1; return o; });

            var result = await sut.CreateAsync(dto);
            Assert.Equal("ORD1", result.OrderNumber);
            mockOrderRepo.VerifyAll();
            mockLineRepo.VerifyAll();
            mockMachineRepo.VerifyAll();
            mockCustomerRepo.VerifyAll();
            mockPartRepo.VerifyAll();
        }

        [Fact]
        public async Task CreateAsync_WhenDuplicate_ThrowsException()
        {
            var mockRepo = new Mock<IOrderRepository>(MockBehavior.Strict);
            var mockLineRepo = new Mock<ILineRepository>(MockBehavior.Strict);
            var mockMachineRepo = new Mock<IMachineRepository>(MockBehavior.Strict);
            var mockCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
            
            // We need to pass mocks because validation logic runs in parallel
            // If we don't setup them, it might fail or succeed depending on timing if we don't pass them? 
            // Actually we do pass them.
            // But if Duplicate check fails, does it wait for others?
            // Yes, Task.WhenAll waits for all. So all must return.
            // So we need to setup all lookups even if duplicate check fails.
            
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

            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAsync(dto));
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
