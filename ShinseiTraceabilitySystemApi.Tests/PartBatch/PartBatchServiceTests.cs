using Moq;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using Xunit;

namespace ShinseiTraceabilitySystemApi.Tests.PartBatchTests
{
    public class PartBatchServiceTests
    {
        private readonly Mock<IPartBatchRepository> _mockRepo;
        private readonly Mock<IPartRepository> _mockPartRepo;
        private readonly Mock<IProductPartRepository> _mockProductPartRepo;
        private readonly Mock<IProductRepository> _mockProductRepo;
        private readonly PartBatchService _service;
        private readonly Mock<IPartHistoryService> _mockHistoryService;
        private readonly Mock<IAreaRepository> _mockAreaRepository;
        private readonly Mock<IOrderItemRepository> _mockOrderItemRepository;
        
        public PartBatchServiceTests()
        {
            _mockRepo = new Mock<IPartBatchRepository>();
            _mockPartRepo = new Mock<IPartRepository>();
            _mockProductPartRepo = new Mock<IProductPartRepository>();
            _mockProductRepo = new Mock<IProductRepository>();
            _mockHistoryService = new Mock<IPartHistoryService>();
            _mockAreaRepository = new Mock<IAreaRepository>();
            _mockOrderItemRepository = new Mock<IOrderItemRepository>();

            _mockOrderItemRepository.Setup(x => x.GetAllAsync(
                It.IsAny<Expression<Func<OrderItem, bool>>>(),
                It.IsAny<Func<IQueryable<OrderItem>, IOrderedQueryable<OrderItem>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()
            )).ReturnsAsync(new List<OrderItem>());

            _service = new PartBatchService(
                _mockRepo.Object,
                _mockPartRepo.Object,
                _mockProductPartRepo.Object,
                _mockProductRepo.Object,
                _mockHistoryService.Object,
                _mockAreaRepository.Object,
                _mockOrderItemRepository.Object
            );
        }

        [Fact]
        public async Task GetAvailableByPartIdAsync_ShouldReturnMappedDtos()
        {
            // Arrange
            int partId = 1;
            var part = new Part { Id = partId, Code = "P001", Name = "Part 1" };

            var batch1 = new PartBatch 
            { 
                Id = 1, 
                PartId = partId, 
                Status = "Available", 
                ExpiredDate = DateTime.Now.AddDays(10), 
                StkNumber = "STK002", 
                Quantity = 10,
                ReceivedDate = DateTime.Now 
            };
            
            _mockPartRepo.Setup(x => x.GetByIdAsync(partId)).ReturnsAsync(part);
            
            var returnedBatches = new List<PartBatch> { batch1 };

            _mockRepo.Setup(x => x.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()
            )).ReturnsAsync(returnedBatches);

            // Act
            var result = await _service.GetAvailableByPartIdAsync(partId);

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
            Assert.Equal("P001", result[0].PartCode);
            Assert.Equal("Part 1", result[0].PartName);
            Assert.Equal("-", result[0].ProductName);
            Assert.Equal("STK002", result[0].StkNumber);
        }
        
        [Fact]
        public async Task GetAvailableByPartIdAsync_ShouldThrowKeyNotFound_WhenPartNotFound()
        {
            // Arrange
            int partId = 99;
            _mockPartRepo.Setup(x => x.GetByIdAsync(partId)).ReturnsAsync((Part?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetAvailableByPartIdAsync(partId));
        }
    }
}
