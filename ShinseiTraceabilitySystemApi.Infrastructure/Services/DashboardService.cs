using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly IPartRepository _partRepository;
    private readonly IAreaService _areaService;
    private readonly AppDbContext _dbContext;

    public DashboardService(
        IPartRepository partRepository,
        IAreaService areaService,
        AppDbContext dbContext)
    {
        _partRepository = partRepository;
        _areaService = areaService;
        _dbContext = dbContext;
    }

    public async Task<StkTrackingSummaryDto> GetTrackingSummaryAsync()
    {
        var partBatches = await _dbContext.PartBatches
            .Include(pb => pb.PartHistories)
                .ThenInclude(ph => ph.Area)
            .ToListAsync();

        int partAcceptanceCount = 0;
        int stockInCount = 0;
        int materialFeedingCount = 0;
        int smtCount = 0;
        int assemblyCount = 0;
        int finishGoodCount = 0;

        foreach (var pb in partBatches)
        {
            var latestHistory = pb.PartHistories
                .OrderBy(h => h.CreatedAt)
                .ThenBy(h => h.Id)
                .LastOrDefault();

            if (latestHistory != null)
            {
                var areaName = latestHistory.Area?.Name ?? "";
                var lowerArea = areaName.ToLower();

                if (lowerArea.Contains("finish good") || lowerArea.Contains("fg"))
                {
                    finishGoodCount++;
                }
                else if (lowerArea.Contains("assy") || lowerArea.Contains("assembly"))
                {
                    assemblyCount++;
                }
                else if (lowerArea.Contains("smt") || latestHistory.Action == PartBatchHistoryAction.Register)
                {
                    smtCount++;
                }
                else if (latestHistory.Action == PartBatchHistoryAction.StockOut)
                {
                    materialFeedingCount++;
                }
                else if (latestHistory.Action == PartBatchHistoryAction.StockIn)
                {
                    stockInCount++;
                }
                else
                {
                    partAcceptanceCount++;
                }
            }
            else
            {
                partAcceptanceCount++;
            }
        }

        var stages = new List<StkProcessCountDto>
        {
            new()
            {
                Stage = "Part Acceptance",
                Label = "Part Acceptance",
                Count = partAcceptanceCount,
                Description = "Penerimaan Part"
            },
            new()
            {
                Stage = "Stock In",
                Label = "Stock In",
                Count = stockInCount,
                Description = "Stock In Warehouse"
            },
            new()
            {
                Stage = "Material Feeding",
                Label = "Material Feeding",
                Count = materialFeedingCount,
                Description = "Feeding ke Produksi"
            },
            new()
            {
                Stage = "SMT",
                Label = "SMT",
                Count = smtCount,
                Description = "Line Produksi SMT"
            },
            new()
            {
                Stage = "Assembly",
                Label = "Assembly",
                Count = assemblyCount,
                Description = "Line Assembly Manual"
            },
            new()
            {
                Stage = "Finish Good",
                Label = "Finish Good",
                Count = finishGoodCount,
                Description = "Barang Jadi (FG)"
            }
        };

        return new StkTrackingSummaryDto
        {
            PartAcceptanceCount = partAcceptanceCount,
            StockInCount = stockInCount,
            MaterialFeedingCount = materialFeedingCount,
            Stages = stages
        };
    }

    public async Task<List<StkTrackingItemDto>> GetStkTrackingTableAsync()
    {
        var partBatches = await _dbContext.PartBatches
            .Include(pb => pb.Part)
                .ThenInclude(p => p.Supplier)
            .Include(pb => pb.Part)
                .ThenInclude(p => p.Customer)
            .Include(pb => pb.Supplier)
            .Include(pb => pb.PartAcceptance)
            .Include(pb => pb.PartHistories)
                .ThenInclude(ph => ph.Area)
            .OrderByDescending(pb => pb.Id)
            .ToListAsync();

        return await MapToStkTrackingItemDtosAsync(partBatches);
    }

    public async Task<PaginatedList<StkTrackingItemDto>> GetStkTrackingTablePaginatedAsync(StkTrackingTableFilter filter)
    {
        var query = _dbContext.PartBatches
            .Include(pb => pb.Part)
                .ThenInclude(p => p.Supplier)
            .Include(pb => pb.Part)
                .ThenInclude(p => p.Customer)
            .Include(pb => pb.Supplier)
            .Include(pb => pb.PartAcceptance)
            .Include(pb => pb.PartHistories)
                .ThenInclude(ph => ph.Area)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(pb =>
                pb.StkNumber.ToLower().Contains(search) ||
                (pb.Part != null && pb.Part.Code.ToLower().Contains(search)) ||
                (pb.Part != null && pb.Part.Name != null && pb.Part.Name.ToLower().Contains(search)) ||
                (pb.Supplier != null && pb.Supplier.Name.ToLower().Contains(search)) ||
                (pb.Part != null && pb.Part.Supplier != null && pb.Part.Supplier.Name.ToLower().Contains(search)) ||
                (pb.Part != null && pb.Part.Customer != null && pb.Part.Customer.Name.ToLower().Contains(search))
            );
        }

        var partBatches = await query
            .OrderByDescending(pb => pb.Id)
            .ToListAsync();

        var allItems = await MapToStkTrackingItemDtosAsync(partBatches);

        if (!string.IsNullOrWhiteSpace(filter.Stage) && !string.Equals(filter.Stage, "All", StringComparison.OrdinalIgnoreCase))
        {
            allItems = allItems.Where(i => string.Equals(i.CurrentStage, filter.Stage.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }

        int totalCount = allItems.Count;
        int page = filter.Page < 1 ? 1 : filter.Page;
        int limit = filter.Limit < 1 ? 10 : filter.Limit;
        int totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / limit));

        var pagedItems = allItems
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToList();

        return new PaginatedList<StkTrackingItemDto>(pagedItems, page, limit, totalPages, totalCount);
    }

    private async Task<List<StkTrackingItemDto>> MapToStkTrackingItemDtosAsync(List<PartBatch> partBatches)
    {
        if (partBatches == null || !partBatches.Any())
            return new List<StkTrackingItemDto>();

        var result = new List<StkTrackingItemDto>();

        foreach (var pb in partBatches)
        {
            var histories = pb.PartHistories.OrderBy(h => h.CreatedAt).ThenBy(h => h.Id).ToList();

            var acceptanceHistory = histories.FirstOrDefault(h => h.Action == PartBatchHistoryAction.Acceptance);
            var stockInHistory = histories.FirstOrDefault(h => h.Action == PartBatchHistoryAction.StockIn);
            var stockOutHistory = histories.FirstOrDefault(h => h.Action == PartBatchHistoryAction.StockOut);
            var smtHistory = histories.LastOrDefault(h => (h.Area != null && h.Area.Name.ToLower().Contains("smt")) || h.Action == PartBatchHistoryAction.Register);
            var assemblyHistory = histories.FirstOrDefault(h => h.Area != null && (h.Area.Name.ToLower().Contains("assy") || h.Area.Name.ToLower().Contains("assembly")));
            var fgHistory = histories.FirstOrDefault(h => h.Area != null && (h.Area.Name.ToLower().Contains("finish good") || h.Area.Name.ToLower().Contains("fg")));

            string? partAcceptanceDate = acceptanceHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm")
                ?? (pb.PartAcceptance?.CreatedAt.ToString("dd/MM/yyyy HH:mm") ?? pb.ReceivedDate.ToString("dd/MM/yyyy HH:mm"));
            string? stockInDate = stockInHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            string? materialFeedingDate = stockOutHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            string? smtDate = smtHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            string? assemblyDate = assemblyHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            string? finishGoodDate = fgHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm");

            var latestHistory = histories.LastOrDefault();
            string currentStage = "Part Acceptance";

            if (latestHistory != null)
            {
                var latestArea = latestHistory.Area?.Name?.ToLower() ?? "";
                if (latestArea.Contains("finish good") || latestArea.Contains("fg"))
                {
                    currentStage = "Finish Good";
                }
                else if (latestArea.Contains("assy") || latestArea.Contains("assembly"))
                {
                    currentStage = "Assembly";
                }
                else if (latestArea.Contains("smt") || latestHistory.Action == PartBatchHistoryAction.Register)
                {
                    currentStage = "SMT";
                }
                else if (latestHistory.Action == PartBatchHistoryAction.StockOut)
                {
                    currentStage = "Material Feeding";
                }
                else if (latestHistory.Action == PartBatchHistoryAction.StockIn)
                {
                    currentStage = "Stock In";
                }
                else
                {
                    currentStage = "Part Acceptance";
                }
            }

            var timelines = new StkTimelineDatesDto
            {
                PartAcceptance = partAcceptanceDate,
                StockIn = stockInDate,
                MaterialFeeding = materialFeedingDate,
                Smt = smtDate,
                Assembly = assemblyDate,
                FinishGood = finishGoodDate
            };

            var lastUpdated = latestHistory?.CreatedAt.ToString("dd/MM/yyyy HH:mm") ?? pb.CreatedAt.ToString("dd/MM/yyyy HH:mm");

            result.Add(new StkTrackingItemDto
            {
                Id = pb.Id,
                StkNumber = pb.StkNumber,
                PartCode = pb.Part?.Code ?? "-",
                PartName = pb.Part?.Name ?? "-",
                SupplierName = pb.Supplier?.Name ?? pb.Part?.Supplier?.Name,
                CustomerName = pb.Part?.Customer?.Name,
                Quantity = pb.Quantity,
                CurrentStage = currentStage,
                Timelines = timelines,
                LastUpdated = lastUpdated
            });
        }

        return result;
    }

    public async Task<List<AreaStkSummaryDto>> GetStkByAreaAsync()
    {
        var latestHistoryIds = _dbContext.PartHistories
            .GroupBy(history => history.PartBatchId)
            .Select(group => group.Max(history => history.Id));

        var countsByArea = await _dbContext.PartHistories
            .Where(history => latestHistoryIds.Contains(history.Id) && history.AreaId > 0)
            .GroupBy(history => history.AreaId)
            .Select(group => new
            {
                AreaId = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(x => x.AreaId, x => x.Count);

        var total = countsByArea.Values.Sum();
        var areas = await _dbContext.Areas
            .OrderBy(area => area.Id)
            .ToListAsync();

        return areas.Select(area =>
        {
            countsByArea.TryGetValue(area.Id, out var count);
            return new AreaStkSummaryDto
            {
                AreaId = area.Id,
                AreaName = area.Name,
                StkCount = count,
                Percentage = total > 0
                    ? Math.Round((double)count / total * 100, 1)
                    : 0
            };
        }).ToList();
    }

    public async Task<WarehouseDashboardDto> GetWarehouseDashboardDataAsync()
    {
        var allPartBatches = await _dbContext.PartBatches
            .Include(pb => pb.Part)
            .Include(pb => pb.PartAcceptance)
                .ThenInclude(pa => pa.Area)
            .Include(pb => pb.PartHistories)
                .ThenInclude(ph => ph.Area)
            .ToListAsync();

        var allAreas = await _dbContext.Areas.OrderBy(a => a.Id).ToListAsync();
        var defaultArea = allAreas.FirstOrDefault(a => a.Name.ToLower().Contains("receiving"))
            ?? allAreas.FirstOrDefault(a => a.Name.ToLower().Contains("warehouse 1"))
            ?? allAreas.FirstOrDefault();

        var distinctAreaNames = allAreas
            .Select(a => a.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var warehouseAreas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var receivingAreas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var areaName in distinctAreaNames)
        {
            if (await _areaService.IsWarehouseAreaAsync(areaName))
                warehouseAreas.Add(areaName);
            if (await _areaService.IsReceivingAreaAsync(areaName))
                receivingAreas.Add(areaName);
        }

        var today = DateTime.Today;
        var startOfMonth = new DateTime(today.Year, today.Month, 1);
        var startOfNextMonth = startOfMonth.AddMonths(1);

        var batchStates = allPartBatches.Select(pb =>
        {
            var latestHistory = pb.PartHistories.OrderBy(h => h.CreatedAt).ThenBy(h => h.Id).LastOrDefault();
            var area = latestHistory?.Area ?? pb.PartAcceptance?.Area ?? defaultArea;
            var action = latestHistory?.Action ?? PartBatchHistoryAction.Acceptance;
            var createdAt = latestHistory?.CreatedAt ?? pb.PartAcceptance?.CreatedAt ?? pb.ReceivedDate;
            return new
            {
                Batch = pb,
                Area = area,
                AreaId = area?.Id ?? (defaultArea?.Id ?? 1),
                AreaName = area?.Name ?? "",
                Action = action,
                CreatedAt = createdAt
            };
        }).ToList();

        // Total Part Acceptance Ready Bulan Ini (Area Warehouse 1, Warehouse 2, Receiving dan action Acceptance di bulan ini)
        var readyHistoriesMonth = batchStates
            .Where(h => (warehouseAreas.Contains(h.AreaName) || receivingAreas.Contains(h.AreaName)) &&
                        h.Action == PartBatchHistoryAction.Acceptance &&
                        h.CreatedAt >= startOfMonth && h.CreatedAt < startOfNextMonth)
            .ToList();
        int totalPartAcceptanceReady = readyHistoriesMonth.Count;
        long totalPartAcceptanceReadyQuantity = readyHistoriesMonth.Sum(h => (long)h.Batch.Quantity);

        // Total Part Sudah di Stock In Bulan Ini (Area Warehouse 1, Warehouse 2 dan action StockIn di bulan ini)
        var stockInHistoriesMonth = batchStates
            .Where(h => warehouseAreas.Contains(h.AreaName) &&
                        h.Action == PartBatchHistoryAction.StockIn &&
                        h.CreatedAt >= startOfMonth && h.CreatedAt < startOfNextMonth)
            .ToList();
        int totalPartStockIn = stockInHistoriesMonth.Count;
        long totalPartStockInQuantity = stockInHistoriesMonth.Sum(h => (long)h.Batch.Quantity);

        // Total Material Feeding Bulan Ini (Total Part/Item dan Total Quantity)
        var materialFeedingItemsQuery = _dbContext.MaterialFeedingItems
            .Include(mfi => mfi.MaterialFeeding)
            .Include(mfi => mfi.PartBatch)
            .Where(mfi => mfi.MaterialFeeding != null &&
                          mfi.MaterialFeeding.ProcessedDate >= startOfMonth &&
                          mfi.MaterialFeeding.ProcessedDate < startOfNextMonth);

        int totalMaterialFeeding = await materialFeedingItemsQuery
            .Select(item => item.PartBatchId).Distinct().CountAsync();

        long totalMaterialFeedingQuantity = await materialFeedingItemsQuery
            .SumAsync(item => (long)(item.AllocatedQuantity ?? (item.PartBatch != null ? item.PartBatch.Quantity : 0)));

        // Total Part di Warehouse (total seluruh master part terdaftar di sistem)
        int totalPartsInWarehouse = await _dbContext.Parts.CountAsync();

        // Total Kuantitas Part di Warehouse (seluruh STK yang saat ini berada di area Warehouse)
        var warehouseHistories = batchStates
            .Where(h => warehouseAreas.Contains(h.AreaName))
            .ToList();

        long totalPartQuantity = warehouseHistories
            .Sum(h => (long)h.Batch.Quantity);

        // Total STK berdasarkan Area (menampilkan seluruh area yang terdaftar di database)
        var totalStkCount = batchStates.Count;

        var stkCountsByArea = batchStates
            .Where(h => h.AreaId > 0)
            .GroupBy(h => h.AreaId)
            .ToDictionary(g => g.Key, g => g.Count());

        var stkByArea = allAreas.Select(area =>
        {
            stkCountsByArea.TryGetValue(area.Id, out int count);
            return new AreaStkSummaryDto
            {
                AreaId = area.Id,
                AreaName = area.Name,
                StkCount = count,
                Percentage = totalStkCount > 0 ? Math.Round((double)count / totalStkCount * 100, 1) : 0
            };
        })
        .OrderBy(a => a.AreaId)
        .ToList();

        // Part Tanpa Rak (Part aktif yang belum memiliki mapping lokasi di PartLocations)
        var partsWithoutRack = await _dbContext.Parts
            .Include(p => p.Customer)
            .Include(p => p.Supplier)
            .Include(p => p.PartLocations)
            .Include(p => p.PartBatches)
            .Where(p => !p.PartLocations.Any())
            .Take(25)
            .Select(p => new PartWithoutRackDto
            {
                Id = p.Id,
                PartCode = p.Code,
                PartName = p.Name,
                CustomerName = p.Customer != null ? p.Customer.Name : null,
                SupplierName = p.Supplier != null ? p.Supplier.Name : null,
                TotalQuantity = p.PartBatches.Sum(pb => (long)pb.Quantity),
                StkCount = p.PartBatches.Count,
                Status = "No Rack Assigned"
            })
            .ToListAsync();

        // Recent Part Acceptances (STK Log)
        var recentAcceptancesEntities = await _dbContext.PartAcceptances
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Part)
                    .ThenInclude(p => p.Supplier)
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Part)
                    .ThenInclude(p => p.PartLocations)
                        .ThenInclude(pl => pl.Location)
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Supplier)
            .OrderByDescending(pa => pa.Id)
            .Take(10)
            .ToListAsync();

        var recentAcceptances = recentAcceptancesEntities.Select(pa =>
        {
            var firstLoc = pa.PartBatch?.Part?.PartLocations?.FirstOrDefault()?.Location;
            return new RecentAcceptanceLogDto
            {
                Id = pa.Id,
                StkNumber = pa.PartBatch != null ? pa.PartBatch.StkNumber : string.Empty,
                SupplierName = pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name,
                PartCode = pa.PartBatch?.Part?.Code ?? string.Empty,
                PartName = pa.PartBatch?.Part?.Name ?? string.Empty,
                Quantity = pa.PartBatch?.Quantity ?? 0,
                RackLocation = firstLoc != null ? PartAcceptanceMapper.FormatLocationName(firstLoc) : "UNASSIGNED",
                ReceivedDate = pa.ReceivedDate,
                Status = "Ready"
            };
        }).ToList();

        // Inbound Trend (Data trend harian, mingguan, bulanan pada tahun berjalan berdasarkan Customer & Supplier)
        var trendData = await GenerateInboundTrendAsync();

        return new WarehouseDashboardDto
        {
            TotalPartAcceptanceReady = totalPartAcceptanceReady,
            TotalPartAcceptanceReadyQuantity = totalPartAcceptanceReadyQuantity,
            TotalPartStockIn = totalPartStockIn,
            TotalPartStockInQuantity = totalPartStockInQuantity,
            TotalMaterialFeeding = totalMaterialFeeding,
            TotalMaterialFeedingQuantity = totalMaterialFeedingQuantity,
            TotalPartsInWarehouse = totalPartsInWarehouse,
            TotalPartQuantity = totalPartQuantity,
            StkByArea = stkByArea,
            PartsWithoutRack = partsWithoutRack,
            RecentAcceptances = recentAcceptances,
            InboundTrend = trendData
        };
    }

    public async Task<PaginatedList<PartWithoutRackDto>> GetPartsWithoutRackPaginatedAsync(BaseFilter filter)
    {
        var query = _dbContext.Parts
            .Include(p => p.Customer)
            .Include(p => p.Supplier)
            .Include(p => p.PartLocations)
            .Include(p => p.PartBatches)
            .Where(p => !p.PartLocations.Any());

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(p =>
                p.Code.ToLower().Contains(search) ||
                p.Name.ToLower().Contains(search) ||
                (p.Desc != null && p.Desc.ToLower().Contains(search)) ||
                (p.Customer != null && p.Customer.Name.ToLower().Contains(search)) ||
                (p.Supplier != null && p.Supplier.Name.ToLower().Contains(search)));
        }

        var total = await query.CountAsync();
        var limit = filter.Limit <= 0 ? 10 : filter.Limit;
        var page = filter.Page <= 0 ? 1 : filter.Page;
        var totalPages = (int)Math.Ceiling((double)total / limit);

        var items = await query
            .OrderByDescending(p => p.Id)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(p => new PartWithoutRackDto
            {
                Id = p.Id,
                PartCode = p.Code,
                PartName = p.Name,
                CustomerName = p.Customer != null ? p.Customer.Name : null,
                SupplierName = p.Supplier != null ? p.Supplier.Name : null,
                TotalQuantity = p.PartBatches.Sum(pb => (long)pb.Quantity),
                StkCount = p.PartBatches.Count,
                Status = "No Rack Assigned"
            })
            .ToListAsync();

        return new PaginatedList<PartWithoutRackDto>(items, page, limit, totalPages, total);
    }

    public async Task<PaginatedList<RecentAcceptanceLogDto>> GetRecentAcceptancesPaginatedAsync(BaseFilter filter)
    {
        var query = _dbContext.PartAcceptances
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Part)
                    .ThenInclude(p => p.Supplier)
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Part)
                    .ThenInclude(p => p.PartLocations)
                        .ThenInclude(pl => pl.Location)
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Supplier)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(pa =>
                pa.PartBatch.StkNumber.ToLower().Contains(search) ||
                pa.PartBatch.Part.Code.ToLower().Contains(search) ||
                pa.PartBatch.Part.Name.ToLower().Contains(search) ||
                (pa.PartBatch.Supplier != null && pa.PartBatch.Supplier.Name.ToLower().Contains(search)) ||
                (pa.PartBatch.Part.Supplier != null && pa.PartBatch.Part.Supplier.Name.ToLower().Contains(search)));
        }

        var total = await query.CountAsync();
        var limit = filter.Limit <= 0 ? 10 : filter.Limit;
        var page = filter.Page <= 0 ? 1 : filter.Page;
        var totalPages = (int)Math.Ceiling((double)total / limit);

        var entities = await query
            .OrderByDescending(pa => pa.Id)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync();

        var items = entities.Select(pa =>
        {
            var firstLoc = pa.PartBatch?.Part?.PartLocations?.FirstOrDefault()?.Location;
            return new RecentAcceptanceLogDto
            {
                Id = pa.Id,
                StkNumber = pa.PartBatch != null ? pa.PartBatch.StkNumber : string.Empty,
                SupplierName = pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name,
                PartCode = pa.PartBatch?.Part?.Code ?? string.Empty,
                PartName = pa.PartBatch?.Part?.Name ?? string.Empty,
                Quantity = pa.PartBatch?.Quantity ?? 0,
                RackLocation = firstLoc != null ? PartAcceptanceMapper.FormatLocationName(firstLoc) : "UNASSIGNED",
                ReceivedDate = pa.ReceivedDate,
                Status = "Ready"
            };
        }).ToList();

        return new PaginatedList<RecentAcceptanceLogDto>(items, page, limit, totalPages, total);
    }

    private async Task<WarehouseTrendDto> GenerateInboundTrendAsync()
    {
        var currentYear = DateTime.Now.Year;
        var startOfYear = new DateTime(currentYear, 1, 1);

        // Ambil data PartAcceptance di tahun berjalan
        var acceptancesInYear = await _dbContext.PartAcceptances
            .Where(pa => pa.ReceivedDate >= startOfYear)
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Part)
                    .ThenInclude(p => p.Customer)
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Part)
                    .ThenInclude(p => p.Supplier)
            .Include(pa => pa.PartBatch)
                .ThenInclude(pb => pb.Supplier)
            .ToListAsync();

        // Identifikasi Customer Keys & Supplier Keys (diurutkan berdasarkan total volume kuantitas terbanyak)
        var customerKeys = acceptancesInYear
            .Where(pa => !string.IsNullOrWhiteSpace(pa.PartBatch?.Part?.Customer?.Name))
            .GroupBy(pa => pa.PartBatch!.Part!.Customer!.Name)
            .OrderByDescending(g => g.Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0)))
            .Select(g => g.Key)
            .ToList();

        var supplierKeys = acceptancesInYear
            .Where(pa => !string.IsNullOrWhiteSpace(pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name))
            .GroupBy(pa => pa.PartBatch?.Supplier?.Name ?? pa.PartBatch!.Part!.Supplier!.Name)
            .OrderByDescending(g => g.Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0)))
            .Select(g => g.Key)
            .ToList();

        // Fallback keys jika database belum memiliki cukup data
        if (!customerKeys.Any())
        {
            var dbCustomers = await _dbContext.Customers.Select(c => c.Name).ToListAsync();
            customerKeys = dbCustomers.Any() ? dbCustomers : new List<string> { "PT Shinsei Densi", "PT Toho Precision", "Customer A", "Customer B" };
        }

        if (!supplierKeys.Any())
        {
            var dbSuppliers = await _dbContext.Suppliers.Select(s => s.Name).ToListAsync();
            supplierKeys = dbSuppliers.Any() ? dbSuppliers : new List<string> { "Murata", "Panasonic", "TDK", "Rohm", "Nichicon" };
        }

        // 1. Harian (Senin - Minggu di minggu berjalan)
        var today = DateTime.Today;
        int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
        var startOfWeek = today.AddDays(-1 * diff);
        var dayNames = new[] { "Sen", "Sel", "Rab", "Kam", "Jum", "Sab", "Min" };

        var dailyByCustomer = new List<TrendDataPointDto>();
        var dailyBySupplier = new List<TrendDataPointDto>();

        for (int i = 0; i < 7; i++)
        {
            var dayDate = startOfWeek.AddDays(i);
            var dayAcceptances = acceptancesInYear.Where(pa => pa.ReceivedDate.Date == dayDate.Date).ToList();

            var custValues = new Dictionary<string, long>();
            foreach (var key in customerKeys)
            {
                var sum = dayAcceptances
                    .Where(pa => (pa.PartBatch?.Part?.Customer?.Name ?? "") == key)
                    .Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0));
                custValues[key] = sum;
            }

            var suppValues = new Dictionary<string, long>();
            foreach (var key in supplierKeys)
            {
                var sum = dayAcceptances
                    .Where(pa => (pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name ?? "") == key)
                    .Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0));
                suppValues[key] = sum;
            }

            dailyByCustomer.Add(new TrendDataPointDto { Period = dayNames[i], Values = custValues });
            dailyBySupplier.Add(new TrendDataPointDto { Period = dayNames[i], Values = suppValues });
        }

        // 2. Mingguan (Minggu 1 - 4/5 di bulan berjalan)
        var currentMonth = today.Month;
        var daysInMonth = DateTime.DaysInMonth(currentYear, currentMonth);

        var weeklyByCustomer = new List<TrendDataPointDto>();
        var weeklyBySupplier = new List<TrendDataPointDto>();

        int weekCount = (daysInMonth + 6) / 7;
        for (int w = 1; w <= Math.Min(weekCount, 5); w++)
        {
            int startDay = (w - 1) * 7 + 1;
            int endDay = Math.Min(w * 7, daysInMonth);

            var weekAcceptances = acceptancesInYear.Where(pa =>
                pa.ReceivedDate.Year == currentYear &&
                pa.ReceivedDate.Month == currentMonth &&
                pa.ReceivedDate.Day >= startDay &&
                pa.ReceivedDate.Day <= endDay).ToList();

            var custValues = new Dictionary<string, long>();
            foreach (var key in customerKeys)
            {
                var sum = weekAcceptances
                    .Where(pa => (pa.PartBatch?.Part?.Customer?.Name ?? "") == key)
                    .Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0));
                custValues[key] = sum;
            }

            var suppValues = new Dictionary<string, long>();
            foreach (var key in supplierKeys)
            {
                var sum = weekAcceptances
                    .Where(pa => (pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name ?? "") == key)
                    .Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0));
                suppValues[key] = sum;
            }

            weeklyByCustomer.Add(new TrendDataPointDto { Period = $"Minggu {w}", Values = custValues });
            weeklyBySupplier.Add(new TrendDataPointDto { Period = $"Minggu {w}", Values = suppValues });
        }

        // 3. Bulanan (Jan - Des di tahun berjalan)
        var monthNames = new[] { "Jan", "Feb", "Mar", "Apr", "Mei", "Jun", "Jul", "Agu", "Sep", "Okt", "Nov", "Des" };
        var monthlyByCustomer = new List<TrendDataPointDto>();
        var monthlyBySupplier = new List<TrendDataPointDto>();

        for (int m = 1; m <= 12; m++)
        {
            var monthAcceptances = acceptancesInYear.Where(pa =>
                pa.ReceivedDate.Year == currentYear &&
                pa.ReceivedDate.Month == m).ToList();

            var custValues = new Dictionary<string, long>();
            foreach (var key in customerKeys)
            {
                var sum = monthAcceptances
                    .Where(pa => (pa.PartBatch?.Part?.Customer?.Name ?? "") == key)
                    .Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0));
                custValues[key] = sum;
            }

            var suppValues = new Dictionary<string, long>();
            foreach (var key in supplierKeys)
            {
                var sum = monthAcceptances
                    .Where(pa => (pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name ?? "") == key)
                    .Sum(pa => (long)(pa.PartBatch?.Quantity ?? 0));
                suppValues[key] = sum;
            }

            monthlyByCustomer.Add(new TrendDataPointDto { Period = monthNames[m - 1], Values = custValues });
            monthlyBySupplier.Add(new TrendDataPointDto { Period = monthNames[m - 1], Values = suppValues });
        }

        return new WarehouseTrendDto
        {
            CustomerKeys = customerKeys,
            SupplierKeys = supplierKeys,
            DailyByCustomer = dailyByCustomer,
            WeeklyByCustomer = weeklyByCustomer,
            MonthlyByCustomer = monthlyByCustomer,
            DailyBySupplier = dailyBySupplier,
            WeeklyBySupplier = weeklyBySupplier,
            MonthlyBySupplier = monthlyBySupplier
        };
    }
}
