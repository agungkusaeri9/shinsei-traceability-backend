using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories;
using ShinseiTraceabilitySystemApi.Infrastructure.Services;
using Xunit;
using AreaEntity = ShinseiTraceabilitySystemApi.Domain.Entites.Area;

namespace ShinseiTraceabilitySystemApi.Tests.DashboardTests
{
    public class DashboardServiceTests
    {
        private AppDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public async Task GetTrackingSummaryAsync_ShouldCalculateCountsCorrectly()
        {
            // Arrange
            using var dbContext = CreateDbContext();

            var wh1 = new AreaEntity { Id = 1, Name = "Warehouse 1" };
            var wh2 = new AreaEntity { Id = 2, Name = "Warehouse 2" };
            var receiving = new AreaEntity { Id = 3, Name = "Receiving Area" };
            var smt = new AreaEntity { Id = 4, Name = "SMT Line 1" };

            dbContext.Areas.AddRange(wh1, wh2, receiving, smt);

            var batch1 = new PartBatch { Id = 1, StkNumber = "STK-001", Quantity = 1000, Status = "AVAILABLE" };
            var batch2 = new PartBatch { Id = 2, StkNumber = "STK-002", Quantity = 2000, Status = "AVAILABLE" };
            var batch3 = new PartBatch { Id = 3, StkNumber = "STK-003", Quantity = 3000, Status = "AVAILABLE" };
            var batch4 = new PartBatch { Id = 4, StkNumber = "STK-004", Quantity = 4000, Status = "AVAILABLE" };
            var batch5 = new PartBatch { Id = 5, StkNumber = "STK-005", Quantity = 5000, Status = "AVAILABLE" };

            dbContext.PartBatches.AddRange(batch1, batch2, batch3, batch4, batch5);

            // Batch 1: History 1 = Acceptance in Receiving -> Latest is Acceptance in Receiving => Part Acceptance Count
            var h1 = new PartHistory { Id = 1, PartBatchId = 1, AreaId = 3, Action = PartBatchHistoryAction.Acceptance };

            // Batch 2: History 2 = Acceptance in WH1, History 3 = StockIn in WH1 -> Latest is StockIn in WH1 => Stock In Count
            var h2 = new PartHistory { Id = 2, PartBatchId = 2, AreaId = 1, Action = PartBatchHistoryAction.Acceptance };
            var h3 = new PartHistory { Id = 3, PartBatchId = 2, AreaId = 1, Action = PartBatchHistoryAction.StockIn };

            // Batch 3: History 4 = Acceptance in WH2, History 5 = StockIn in WH2, History 6 = StockOut in WH2 -> Latest is StockOut in WH2 => Material Feeding Count
            var h4 = new PartHistory { Id = 4, PartBatchId = 3, AreaId = 2, Action = PartBatchHistoryAction.Acceptance };
            var h5 = new PartHistory { Id = 5, PartBatchId = 3, AreaId = 2, Action = PartBatchHistoryAction.StockIn };
            var h6 = new PartHistory { Id = 6, PartBatchId = 3, AreaId = 2, Action = PartBatchHistoryAction.StockOut };

            // Batch 4: History 7 = Acceptance in WH1 -> Latest is Acceptance in WH1 => Part Acceptance Count
            var h7 = new PartHistory { Id = 7, PartBatchId = 4, AreaId = 1, Action = PartBatchHistoryAction.Acceptance };

            // Batch 5: History 8 = StockOut in SMT Line 1 -> SMT area is not Warehouse 1/2 => Should not be counted in Material Feeding
            var h8 = new PartHistory { Id = 8, PartBatchId = 5, AreaId = 4, Action = PartBatchHistoryAction.StockOut };

            dbContext.PartHistories.AddRange(h1, h2, h3, h4, h5, h6, h7, h8);
            await dbContext.SaveChangesAsync();

            var areaRepository = new AreaRepository(dbContext);
            var areaService = new AreaService(areaRepository);
            var partRepository = new PartRepository(dbContext);
            var service = new DashboardService(partRepository, areaService, dbContext);

            // Act
            var result = await service.GetTrackingSummaryAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.PartAcceptanceCount); // Batch 1 (Receiving) & Batch 4 (WH1)
            Assert.Equal(1, result.StockInCount);        // Batch 2 (WH1)
            Assert.Equal(1, result.MaterialFeedingCount); // Batch 3 (WH2)
            Assert.Equal(6, result.Stages.Count);

            var partAcceptanceStage = result.Stages.Find(s => s.Stage == "Part Acceptance");
            Assert.NotNull(partAcceptanceStage);
            Assert.Equal(2, partAcceptanceStage.Count);

            var stockInStage = result.Stages.Find(s => s.Stage == "Stock In");
            Assert.NotNull(stockInStage);
            Assert.Equal(1, stockInStage.Count);

            var feedingStage = result.Stages.Find(s => s.Stage == "Material Feeding");
            Assert.NotNull(feedingStage);
            Assert.Equal(1, feedingStage.Count);
        }

        [Theory]
        [InlineData(false, 3_000_000_000L)]
        [InlineData(true, 2_500_000_000L)]
        public async Task GetWarehouseDashboardDataAsync_CountsDistinctFedStksAndUsesAllocatedQuantities(
            bool allocationAware, long expectedQuantity)
        {
            using var context = CreateDbContext();
            var part = new Part { Name = "Part 1", Code = "PART-1" };
            var firstBatch = new PartBatch { Part = part, StkNumber = "STK-1", Quantity = 1_500_000_000, Status = "Used" };
            var secondBatch = new PartBatch { Part = part, StkNumber = "STK-2", Quantity = 1_500_000_000, Status = "Used" };
            var firstFeeding = new MaterialFeeding
            {
                OrderId = 1, WorkerId = 1, ProcessedDate = DateTime.Today,
                MaterialFeedingItems =
                [
                    new MaterialFeedingItem
                    {
                        PartBatch = firstBatch, AllocatedQuantity = allocationAware ? 500_000_000 : null,
                        Surplus = allocationAware ? 0 : null
                    },
                    new MaterialFeedingItem
                    {
                        PartBatch = secondBatch, AllocatedQuantity = allocationAware ? 1_500_000_000 : null,
                        Surplus = allocationAware ? 0 : null
                    }
                ]
            };
            context.MaterialFeedings.Add(firstFeeding);
            if (allocationAware)
            {
                context.MaterialFeedings.Add(new MaterialFeeding
                {
                    OrderId = 2, WorkerId = 1, ProcessedDate = DateTime.Today,
                    MaterialFeedingItems = [new MaterialFeedingItem
                    {
                        PartBatch = firstBatch, AllocatedQuantity = 500_000_000, Surplus = 500_000_000
                    }]
                });
            }
            context.MaterialFeedings.Add(new MaterialFeeding
            {
                OrderId = 3, WorkerId = 1, ProcessedDate = DateTime.Today.AddMonths(-1),
                MaterialFeedingItems = [new MaterialFeedingItem
                {
                    PartBatch = new PartBatch { Part = part, StkNumber = "STK-OLD", Quantity = 1000, Status = "Used" },
                    AllocatedQuantity = 800, Surplus = 200
                }]
            });
            await context.SaveChangesAsync();
            var service = new DashboardService(new PartRepository(context), new AreaService(new AreaRepository(context)), context);

            var result = await service.GetWarehouseDashboardDataAsync();

            Assert.Equal(2, result.TotalMaterialFeeding);
            Assert.Equal(expectedQuantity, result.TotalMaterialFeedingQuantity);
        }

        [Fact]
        public async Task GetWarehouseDashboardDataAsync_ShouldNotOverflowInboundTrendQuantities()
        {
            using var dbContext = CreateDbContext();
            var customer = new Customer { Id = 1, Code = "CUST-A", Name = "Customer A" };
            var supplier = new Supplier { Id = 1, Code = "SUPP-A", Name = "Supplier A" };
            var part = new Part
            {
                Id = 1,
                Code = "PART-1",
                Name = "Part 1",
                Customer = customer,
                Supplier = supplier
            };
            var firstBatch = new PartBatch
            {
                Id = 1,
                StkNumber = "STK-001",
                Quantity = 1_500_000_000,
                Status = "AVAILABLE",
                Part = part
            };
            var secondBatch = new PartBatch
            {
                Id = 2,
                StkNumber = "STK-002",
                Quantity = 1_500_000_000,
                Status = "AVAILABLE",
                Part = part
            };
            var receivedDate = DateTime.Today;

            dbContext.PartAcceptances.AddRange(
                new PartAcceptance
                {
                    Id = 1,
                    PartBatch = firstBatch,
                    ReceivedDate = receivedDate
                },
                new PartAcceptance
                {
                    Id = 2,
                    PartBatch = secondBatch,
                    ReceivedDate = receivedDate
                });
            await dbContext.SaveChangesAsync();

            var service = new DashboardService(
                new PartRepository(dbContext),
                new AreaService(new AreaRepository(dbContext)),
                dbContext);

            var result = await service.GetWarehouseDashboardDataAsync();

            var currentMonth = result.InboundTrend.MonthlyByCustomer[DateTime.Today.Month - 1];
            Assert.Equal(3_000_000_000L, currentMonth.Values[customer.Name]);
        }
    }
}
