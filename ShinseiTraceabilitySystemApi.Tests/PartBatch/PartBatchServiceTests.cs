using Moq;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using System.Linq.Expressions;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Enums;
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
        private readonly Mock<IAreaService> _mockAreaService;
        
        public PartBatchServiceTests()
        {
            _mockRepo = new Mock<IPartBatchRepository>();
            _mockPartRepo = new Mock<IPartRepository>();
            _mockProductPartRepo = new Mock<IProductPartRepository>();
            _mockProductRepo = new Mock<IProductRepository>();
            _mockHistoryService = new Mock<IPartHistoryService>();
            _mockAreaRepository = new Mock<IAreaRepository>();
            _mockAreaService = new Mock<IAreaService>();
            _mockAreaService.Setup(x => x.IsWarehouseAreaAsync(It.IsAny<string?>())).ReturnsAsync(true);

            _service = new PartBatchService(
                _mockRepo.Object,
                _mockPartRepo.Object,
                _mockProductPartRepo.Object,
                _mockProductRepo.Object,
                _mockHistoryService.Object,
                _mockAreaRepository.Object,
                _mockAreaService.Object
            );
        }

        [Theory]
        [InlineData(2, 3, 100, 200, 3, true)]
        [InlineData(2, 3, 100, 200, 2, false)]
        [InlineData(int.MaxValue, 1, 1, int.MaxValue, 2, true)]
        public async Task GetAllPartBatchesByProductLotQuantity_SumsAllPositionsForEachPart(
            int firstQuantity, int secondQuantity, int lotQuantity, int batchQuantity, int batchCount, bool enoughStock)
        {
            _mockProductRepo.Setup(repo => repo.GetByIdAsync(1))
                .ReturnsAsync(new Product { Id = 1, Name = "Product", Code = "P" });
            _mockProductPartRepo.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<ProductPart, bool>>>(),
                It.IsAny<Func<IQueryable<ProductPart>, IOrderedQueryable<ProductPart>>>(),
                It.IsAny<string>(), It.IsAny<bool>())).ReturnsAsync([
                    new ProductPart { Id = 55, ProductId = 1, PartId = 11, Quantity = firstQuantity, JetNumber = 10 },
                    new ProductPart { Id = 56, ProductId = 1, PartId = 11, Quantity = secondQuantity, JetNumber = 20 }
                ]);
            var batches = Enumerable.Range(1, batchCount).Select(id => new PartBatch
            {
                Id = id, PartId = 11, StkNumber = $"STK-{id}", Quantity = batchQuantity, Status = "AVAILABLE",
                PartHistories = [new PartHistory { Id = id, Action = PartBatchHistoryAction.StockIn,
                    Area = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Name = "Warehouse" } }]
            }).ToList();
            _mockRepo.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<PartBatch, bool>>>(),
                It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                It.IsAny<string>(), It.IsAny<bool>())).ReturnsAsync(batches);
            _mockPartRepo.Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Part, bool>>>(),
                It.IsAny<Func<IQueryable<Part>, IOrderedQueryable<Part>>>(),
                It.IsAny<string>(), It.IsAny<bool>())).ReturnsAsync([new Part { Id = 11, Name = "Part", Code = "PART" }]);

            if (enoughStock)
            {
                var result = await _service.GetAllPartBatchesByProductLotQuantity(1, lotQuantity);
                Assert.Equal(batchCount, result.Count);
                Assert.Equal(batches.Select(batch => batch.Id), result.Select(batch => batch.Id));
            }
            else
            {
                var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    _service.GetAllPartBatchesByProductLotQuantity(1, lotQuantity));
                Assert.Contains("does not have enough quantity", exception.Message);
            }
            Assert.All(batches, batch => Assert.Equal("AVAILABLE", batch.Status));
            _mockRepo.Verify(repo => repo.UpdateAsync(It.IsAny<PartBatch>()), Times.Never);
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
                ReceivedDate = DateTime.Now,
                PartHistories = [new PartHistory
                {
                    Id = 1,
                    Area = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Name = "Warehouse 1" },
                    Action = PartBatchHistoryAction.StockIn
                }]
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
        public void ToPartBatchDto_ShouldMapLatestHistoryLocation()
        {
            var batch = new PartBatch
            {
                Id = 1,
                StkNumber = "STK001",
                Status = "AVAILABLE",
                PartHistories =
                [
                    new PartHistory
                    {
                        Id = 1,
                        AreaId = 2,
                        Area = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 2, Name = "Warehouse 2" },
                        Action = PartBatchHistoryAction.StockOut
                    },
                    new PartHistory
                    {
                        Id = 2,
                        AreaId = 3,
                        Area = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 3, Name = "SMT" },
                        Action = PartBatchHistoryAction.Acceptance
                    }
                ]
            };

            var result = PartBatchMapper.ToPartBatchDto(batch);

            Assert.Equal("Acceptance", result.LatestHistory);
            Assert.Equal("SMT", result.LatestLocation);
        }

        [Fact]
        public void ToStkTrackingItemDto_ShouldMapProductionTimeline()
        {
            var smtDate = new DateTime(2026, 1, 1, 8, 0, 0);
            var assemblyDate = smtDate.AddHours(1);
            var deliveredDate = smtDate.AddHours(2);
            var batch = new PartBatch
            {
                Id = 1,
                StkNumber = "STK001",
                Status = "AVAILABLE",
                ReceivedDate = smtDate.AddDays(-1),
                PartHistories =
                [
                    new PartHistory
                    {
                        Id = 1,
                        AreaId = 3,
                        Action = PartBatchHistoryAction.Finish,
                        CreatedAt = smtDate
                    },
                    new PartHistory
                    {
                        Id = 2,
                        AreaId = 4,
                        Action = PartBatchHistoryAction.Register,
                        CreatedAt = assemblyDate
                    },
                    new PartHistory
                    {
                        Id = 3,
                        AreaId = 5,
                        Action = PartBatchHistoryAction.Delivered,
                        CreatedAt = deliveredDate
                    },
                    new PartHistory
                    {
                        Id = 4,
                        AreaId = 3,
                        Action = PartBatchHistoryAction.Finish,
                        CreatedAt = deliveredDate.AddHours(1)
                    }
                ]
            };

            var result = PartBatchMapper.ToStkTrackingItemDto(batch);

            Assert.Equal(smtDate.ToString("dd/MM/yyyy HH:mm"), result.Timelines.Smt);
            Assert.Equal(assemblyDate.ToString("dd/MM/yyyy HH:mm"), result.Timelines.Assembly);
            Assert.Equal(deliveredDate.ToString("dd/MM/yyyy HH:mm"), result.Timelines.FinishGood);
            Assert.Equal("Finish Good", result.CurrentStage);
        }

        [Fact]
        public async Task GetByStkNumberAsync_ShouldReturnLatestLocation()
        {
            var batch = CreateBatchWithSmtHistory();
            _mockRepo.Setup(repository => repository.GetByAsync(
                    It.IsAny<Expression<Func<PartBatch, bool>>>(),
                    It.Is<string>(includes => includes.Contains("PartHistories.Area"))))
                .ReturnsAsync(batch);

            var result = await _service.GetByStkNumberAsync(batch.StkNumber);

            Assert.Equal("SMT", result.LatestLocation);
        }

        [Fact]
        public async Task UpdateAsync_ShouldReturnLatestLocation()
        {
            var batch = CreateBatchWithSmtHistory();
            _mockRepo.Setup(repository => repository.GetByAsync(
                    It.IsAny<Expression<Func<PartBatch, bool>>>(),
                    It.Is<string>(includes => includes.Contains("PartHistories.Area"))))
                .ReturnsAsync(batch);
            _mockRepo.Setup(repository => repository.UpdateAsync(batch)).ReturnsAsync(batch);

            var result = await _service.UpdateAsync(batch.Id, new PartBatchUpdateDto
            {
                PartId = batch.PartId,
                StkNumber = batch.StkNumber,
                Status = batch.Status,
                Quantity = batch.Quantity,
                ReceivedDate = batch.ReceivedDate
            });

            Assert.Equal("SMT", result!.LatestLocation);
        }

        private static PartBatch CreateBatchWithSmtHistory()
        {
            return new PartBatch
            {
                Id = 1,
                PartId = 1,
                Part = new Part { Id = 1, Code = "P001", Name = "Part 1" },
                StkNumber = "STK001",
                Status = "AVAILABLE",
                Quantity = 10,
                ReceivedDate = DateTime.UtcNow,
                PartHistories =
                [
                    new PartHistory
                    {
                        Id = 1,
                        AreaId = 3,
                        Area = new ShinseiTraceabilitySystemApi.Domain.Entites.Area
                        {
                            Id = 3,
                            Name = "SMT"
                        },
                        Action = PartBatchHistoryAction.Acceptance
                    }
                ]
            };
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

        [Fact]
        public async Task GetAllAsync_FiltersByLatestHistoryAreaId()
        {
            var batches = CreateSampleBatchesForFiltering();
            SetupPagedFilterEvaluation(batches);

            var result = await _service.GetAllAsync(new PartBatchFilter { AreaId = 3 });

            Assert.Single(result.Items);
            Assert.Equal("STK-SMT-REG", result.Items[0].StkNumber);
        }

        [Fact]
        public async Task GetAllAsync_FiltersByLatestHistoryAreaNameCaseInsensitive()
        {
            var batches = CreateSampleBatchesForFiltering();
            SetupPagedFilterEvaluation(batches);

            var result = await _service.GetAllAsync(new PartBatchFilter { Area = "  smt " });

            Assert.Single(result.Items);
            Assert.Equal("STK-SMT-REG", result.Items[0].StkNumber);
        }

        [Fact]
        public async Task GetAllAsync_FiltersByLatestHistoryAction()
        {
            var batches = CreateSampleBatchesForFiltering();
            SetupPagedFilterEvaluation(batches);

            var result = await _service.GetAllAsync(new PartBatchFilter { Action = PartBatchHistoryAction.StockIn });

            Assert.Single(result.Items);
            Assert.Equal("STK-WH-IN", result.Items[0].StkNumber);
        }

        [Fact]
        public async Task GetAllAsync_FiltersByLatestHistoryAreaAndActionTogether()
        {
            var batches = CreateSampleBatchesForFiltering();
            SetupPagedFilterEvaluation(batches);

            var matchingByAreaId = await _service.GetAllAsync(new PartBatchFilter
            {
                AreaId = 3,
                Action = PartBatchHistoryAction.Register
            });
            var matchingByAreaName = await _service.GetAllAsync(new PartBatchFilter
            {
                Area = "Warehouse 1",
                Action = PartBatchHistoryAction.StockIn
            });
            var mismatched = await _service.GetAllAsync(new PartBatchFilter
            {
                AreaId = 3,
                Action = PartBatchHistoryAction.StockIn
            });

            Assert.Single(matchingByAreaId.Items);
            Assert.Equal("STK-SMT-REG", matchingByAreaId.Items[0].StkNumber);
            Assert.Single(matchingByAreaName.Items);
            Assert.Equal("STK-WH-IN", matchingByAreaName.Items[0].StkNumber);
            Assert.Empty(mismatched.Items);
        }

        [Fact]
        public async Task GetAllAsync_WithoutAreaOrActionFilter_IncludesBatchesWithoutHistory()
        {
            var batches = CreateSampleBatchesForFiltering();
            SetupPagedFilterEvaluation(batches);

            var result = await _service.GetAllAsync(new PartBatchFilter());

            Assert.Equal(4, result.Items.Count);
        }

        [Fact]
        public async Task GetAllWithoutPagination_FiltersBySearchAreaIdAndAction()
        {
            var batches = CreateSampleBatchesForFiltering();
            _mockRepo.Setup(repo => repo.GetAllAsync(
                    It.IsAny<Expression<Func<PartBatch, bool>>>(),
                    It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                    It.IsAny<string>(),
                    It.IsAny<bool>()))
                .ReturnsAsync((
                    Expression<Func<PartBatch, bool>>? predicate,
                    Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>? orderBy,
                    string _,
                    bool _) =>
                {
                    var query = batches.AsQueryable();
                    if (predicate != null) query = query.Where(predicate);
                    if (orderBy != null) query = orderBy(query);
                    return query.ToList();
                });

            var result = await _service.GetAllWithoutPagination(new PartBatchFilter
            {
                Search = "STK-ASSY",
                AreaId = 4,
                Action = PartBatchHistoryAction.Finish
            });

            Assert.Single(result);
            Assert.Equal("STK-ASSY-FIN", result[0].StkNumber);
        }

        private void SetupPagedFilterEvaluation(List<PartBatch> batches)
        {
            _mockRepo.Setup(repo => repo.GetPagedAsync(
                    It.IsAny<int>(),
                    It.IsAny<int>(),
                    It.IsAny<Expression<Func<PartBatch, bool>>>(),
                    It.IsAny<Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>>(),
                    It.IsAny<string>()))
                .ReturnsAsync((
                    int page,
                    int limit,
                    Expression<Func<PartBatch, bool>>? predicate,
                    Func<IQueryable<PartBatch>, IOrderedQueryable<PartBatch>>? orderBy,
                    string _) =>
                {
                    var query = batches.AsQueryable();
                    if (predicate != null) query = query.Where(predicate);
                    if (orderBy != null) query = orderBy(query);
                    var items = query.Skip((page - 1) * limit).Take(limit).ToList();
                    var total = query.Count();
                    return new PaginatedList<PartBatch>(items, page, limit, (int)Math.Ceiling(total / (double)limit), total);
                });
        }

        private static List<PartBatch> CreateSampleBatchesForFiltering()
        {
            var warehouse = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 1, Name = "Warehouse 1" };
            var smt = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 3, Name = "SMT" };
            var assy = new ShinseiTraceabilitySystemApi.Domain.Entites.Area { Id = 4, Name = "Assembly" };

            return
            [
                new PartBatch
                {
                    Id = 1,
                    StkNumber = "STK-WH-IN",
                    Status = "AVAILABLE",
                    PartHistories =
                    [
                        new PartHistory { Id = 1, AreaId = 1, Area = warehouse, Action = PartBatchHistoryAction.Acceptance },
                        new PartHistory { Id = 2, AreaId = 1, Area = warehouse, Action = PartBatchHistoryAction.StockIn }
                    ]
                },
                new PartBatch
                {
                    Id = 2,
                    StkNumber = "STK-SMT-REG",
                    Status = "AVAILABLE",
                    PartHistories =
                    [
                        new PartHistory { Id = 3, AreaId = 1, Area = warehouse, Action = PartBatchHistoryAction.StockIn },
                        new PartHistory { Id = 4, AreaId = 3, Area = smt, Action = PartBatchHistoryAction.Register }
                    ]
                },
                new PartBatch
                {
                    Id = 3,
                    StkNumber = "STK-ASSY-FIN",
                    Status = "AVAILABLE",
                    PartHistories =
                    [
                        new PartHistory { Id = 5, AreaId = 3, Area = smt, Action = PartBatchHistoryAction.Finish },
                        new PartHistory { Id = 6, AreaId = 4, Area = assy, Action = PartBatchHistoryAction.Finish }
                    ]
                },
                new PartBatch
                {
                    Id = 4,
                    StkNumber = "STK-NO-HIST",
                    Status = "AVAILABLE",
                    PartHistories = []
                }
            ];
        }
    }
}
