using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;
using Xunit;

namespace ShinseiTraceabilitySystemApi.Tests.PartHistoryTests
{
    public class PartHistoryServiceTests
    {
        private readonly Mock<IPartHistoryRepository> _partHistoryRepositoryMock;
        private readonly Mock<IPartBatchRepository> _partBatchRepositoryMock;
        private readonly PartHistoryService _service;

        public PartHistoryServiceTests()
        {
            _partHistoryRepositoryMock = new Mock<IPartHistoryRepository>();
            _partBatchRepositoryMock = new Mock<IPartBatchRepository>();

            _service = new PartHistoryService(
                _partHistoryRepositoryMock.Object,
                _partBatchRepositoryMock.Object,
                new Mock<IAreaRepository>().Object,
                new Mock<IAreaService>().Object
            );
        }

        [Fact]
        public async Task CreatePartHistory_ShouldCreate_WhenPartBatchExists()
        {
            // Arrange
            var dto = new PartHistoryCreateDto
            {
                StkNumber = "STK001",
                AreaId = 10
            };

            var partBatch = new PartBatch
            {
                Id = 1,
                StkNumber = "STK001"
            };

            _partBatchRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<PartBatch, bool>>>(), ""))
                .ReturnsAsync(partBatch);

            _partHistoryRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<PartHistory>()))
                .ReturnsAsync((PartHistory ph) =>
                {
                    ph.Id = 5;
                    ph.CreatedAt = DateTime.Now;
                    ph.UpdatedAt = ph.CreatedAt;
                    return ph;
                });

            // Act
            var result = await _service.CreatePartHistory(dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(5, result.Id);
            Assert.Equal(partBatch.Id, result.PartBatchId);
            Assert.Equal(dto.AreaId, result.AreaId);
        }

        [Fact]
        public async Task CreatePartHistory_ShouldThrow_WhenPartBatchNotFound()
        {
            // Arrange
            var dto = new PartHistoryCreateDto
            {
                StkNumber = "UNKNOWN",
                AreaId = 10
            };

            _partBatchRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<PartBatch, bool>>>(), ""))
                .ReturnsAsync((PartBatch?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.CreatePartHistory(dto));
        }

        [Fact]
        public async Task GetById_ShouldReturnDto_WhenExists()
        {
            // Arrange
            var entity = new PartHistory
            {
                Id = 3,
                PartBatchId = 1,
                AreaId = 2,
                CreatedAt = DateTime.Now.AddDays(-1),
                UpdatedAt = DateTime.Now
            };

            _partHistoryRepositoryMock
                .Setup(r => r.GetByIdAsync(entity.Id))
                .ReturnsAsync(entity);

            // Act
            var result = await _service.GetById(entity.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(entity.Id, result.Id);
            Assert.Equal(entity.PartBatchId, result.PartBatchId);
            Assert.Equal(entity.AreaId, result.AreaId);
        }

        [Fact]
        public async Task GetById_ShouldThrow_WhenNotFound()
        {
            // Arrange
            _partHistoryRepositoryMock
                .Setup(r => r.GetByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((PartHistory?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetById(1));
        }

        [Fact]
        public async Task Delete_ShouldCallRepository_WhenEntityExists()
        {
            // Arrange
            var entity = new PartHistory { Id = 7 };

            _partHistoryRepositoryMock
                .Setup(r => r.GetByIdAsync(entity.Id))
                .ReturnsAsync(entity);

            // Act
            await _service.Delete(entity.Id);

            // Assert
            _partHistoryRepositoryMock.Verify(r => r.DeleteAsync(entity), Times.Once);
        }

        [Fact]
        public async Task Delete_ShouldThrow_WhenEntityNotFound()
        {
            // Arrange
            _partHistoryRepositoryMock
                .Setup(r => r.GetByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((PartHistory?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.Delete(1));
        }

        [Fact]
        public async Task GetPaginatedList_ShouldReturnMappedDtos_WithFilter()
        {
            // Arrange
            var filter = new PartHistoryFilter
            {
                Page = 1,
                Limit = 10,
                Area = 2,
                PartBatchId = 3
            };

            var entities = new List<PartHistory>
            {
                new PartHistory
                {
                    Id = 1,
                    AreaId = 2,
                    PartBatchId = 3,
                    CreatedAt = DateTime.Now.AddDays(-2),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                },
                new PartHistory
                {
                    Id = 2,
                    AreaId = 2,
                    PartBatchId = 3,
                    CreatedAt = DateTime.Now.AddDays(-1),
                    UpdatedAt = DateTime.Now
                }
            };

            var pagedResult = new PaginatedList<PartHistory>(
                entities,
                page: 1,
                limit: 10,
                totalPages: 1,
                total: entities.Count
            );

            _partHistoryRepositoryMock
                .Setup(r => r.GetPagedAsync(
                    filter.Page,
                    filter.Limit,
                    It.IsAny<Expression<Func<PartHistory, bool>>>(),
                    It.IsAny<Func<IQueryable<PartHistory>, IOrderedQueryable<PartHistory>>>(),
                    ""
                ))
                .ReturnsAsync(pagedResult);

            // Act
            var result = await _service.GetPaginatedList(filter);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(filter.Page, result.Page);
            Assert.Equal(filter.Limit, result.Limit);
            Assert.Equal(entities.Count, result.Items.Count);
            Assert.All(result.Items, dto =>
            {
                Assert.Equal(2, dto.AreaId);
                Assert.Equal(3, dto.PartBatchId);
            });
        }

        [Fact]
        public async Task UpdatePartHistory_ShouldUpdateAreaAndBatch_WhenValid()
        {
            // Arrange
            var existing = new PartHistory
            {
                Id = 10,
                AreaId = 1,
                PartBatchId = 1,
                CreatedAt = DateTime.Now.AddDays(-3),
                UpdatedAt = DateTime.Now.AddDays(-2)
            };

            var dto = new PartHistoryUpdateDto
            {
                AreaId = 5,
                StkNumber = "STK123"
            };

            var partBatch = new PartBatch
            {
                Id = 99,
                StkNumber = "STK123"
            };

            _partHistoryRepositoryMock
                .Setup(r => r.GetByIdAsync(existing.Id))
                .ReturnsAsync(existing);

            _partHistoryRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<PartHistory, bool>>>(), ""))
                .ReturnsAsync((PartHistory?)null);

            _partBatchRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<PartBatch, bool>>>(), ""))
                .ReturnsAsync(partBatch);

            _partHistoryRepositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<PartHistory>()))
                .ReturnsAsync((PartHistory ph) => ph);

            // Act
            var result = await _service.UpdatePartHistory(existing.Id, dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(dto.AreaId.Value, result.AreaId);
            Assert.Equal(partBatch.Id, result.PartBatchId);
        }

        [Fact]
        public async Task UpdatePartHistory_ShouldThrow_WhenEntityNotFound()
        {
            // Arrange
            var dto = new PartHistoryUpdateDto
            {
                AreaId = 5
            };

            _partHistoryRepositoryMock
                .Setup(r => r.GetByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((PartHistory?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.UpdatePartHistory(1, dto));
        }

        [Fact]
        public async Task UpdatePartHistory_ShouldThrow_WhenDuplicateAreaForOtherPartHistory()
        {
            // Arrange
            var existing = new PartHistory
            {
                Id = 10,
                AreaId = 1,
                PartBatchId = 1
            };

            var dto = new PartHistoryUpdateDto
            {
                AreaId = 5
            };

            var duplicate = new PartHistory
            {
                Id = 11,
                AreaId = 5,
                PartBatchId = 2
            };

            _partHistoryRepositoryMock
                .Setup(r => r.GetByIdAsync(existing.Id))
                .ReturnsAsync(existing);

            _partHistoryRepositoryMock
                .Setup(r => r.GetByAsync(It.IsAny<Expression<Func<PartHistory, bool>>>(), ""))
                .ReturnsAsync(duplicate);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UpdatePartHistory(existing.Id, dto));
        }
    }
}
