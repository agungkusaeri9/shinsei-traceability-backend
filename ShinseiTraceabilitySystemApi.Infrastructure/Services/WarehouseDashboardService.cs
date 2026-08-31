using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ShinseiTraceabilitySystemApi.Application.Common;
using ShinseiTraceabilitySystemApi.Application.Dtos;
using ShinseiTraceabilitySystemApi.Application.Filters;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Services;
using ShinseiTraceabilitySystemApi.Application.Mappers;
using ShinseiTraceabilitySystemApi.Domain.Entites;
using ShinseiTraceabilitySystemApi.Domain.Enums;
using ShinseiTraceabilitySystemApi.Infrastructure.Persistance;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Services;

public class WarehouseDashboardService : IWarehouseDashboardService
{
    private readonly AppDbContext _dbContext;

    public WarehouseDashboardService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private static bool IsWarehouseArea(string? areaName)
    {
        if (string.IsNullOrWhiteSpace(areaName)) return false;
        var lower = areaName.Trim().ToLower();
        return lower == "warehouse" || lower == "warehouse 1" || lower == "warehouse 2" || lower.Contains("warehouse");
    }

    public async Task<WarehouseDashboardDto> GetWarehouseDashboardDataAsync()
    {
        // 1. Dapatkan PartHistory terbaru untuk setiap PartBatch (berdasarkan ID tertinggi)
        var latestHistoryIds = await _dbContext.PartHistories
            .GroupBy(ph => ph.PartBatchId)
            .Select(g => g.Max(ph => ph.Id))
            .ToListAsync();

        var latestHistories = await _dbContext.PartHistories
            .Where(ph => latestHistoryIds.Contains(ph.Id))
            .Include(ph => ph.Area)
            .Include(ph => ph.PartBatch)
                .ThenInclude(pb => pb.Part)
            .ToListAsync();

        var today = DateTime.Today;
        var startOfMonth = new DateTime(today.Year, today.Month, 1);
        var startOfNextMonth = startOfMonth.AddMonths(1);

        // Total Part Acceptance Ready Bulan Ini (History terakhir area Warehouse 1/2 dan action Acceptance di bulan ini)
        var readyHistoriesMonth = latestHistories
            .Where(h => IsWarehouseArea(h.Area?.Name) &&
                        h.Action == PartBatchHistoryAction.Acceptance &&
                        h.CreatedAt >= startOfMonth && h.CreatedAt < startOfNextMonth)
            .ToList();
        int totalPartAcceptanceReady = readyHistoriesMonth.Count;
        long totalPartAcceptanceReadyQuantity = readyHistoriesMonth.Sum(h => (long)h.PartBatch.Quantity);

        // Total Part Sudah di Stock In Bulan Ini (History terakhir area Warehouse 1/2 dan action StockIn di bulan ini)
        var stockInHistoriesMonth = latestHistories
            .Where(h => IsWarehouseArea(h.Area?.Name) &&
                        h.Action == PartBatchHistoryAction.StockIn &&
                        h.CreatedAt >= startOfMonth && h.CreatedAt < startOfNextMonth)
            .ToList();
        int totalPartStockIn = stockInHistoriesMonth.Count;
        long totalPartStockInQuantity = stockInHistoriesMonth.Sum(h => (long)h.PartBatch.Quantity);

        // Total Material Feeding Bulan Ini (Total Part/Item dan Total Quantity)
        var materialFeedingItemsQuery = _dbContext.MaterialFeedingItems
            .Include(mfi => mfi.MaterialFeeding)
            .Include(mfi => mfi.PartBatch)
            .Where(mfi => mfi.MaterialFeeding != null &&
                          mfi.MaterialFeeding.ProcessedDate >= startOfMonth &&
                          mfi.MaterialFeeding.ProcessedDate < startOfNextMonth);

        int totalMaterialFeeding = await materialFeedingItemsQuery.CountAsync();

        long totalMaterialFeedingQuantity = await materialFeedingItemsQuery
            .SumAsync(mfi => (long)(mfi.PartBatch != null ? mfi.PartBatch.Quantity : 0));

        // Total Part di Warehouse (total seluruh master part terdaftar di sistem)
        int totalPartsInWarehouse = await _dbContext.Parts.CountAsync();

        // Total Kuantitas Part di Warehouse (seluruh STK yang saat ini berada di area Warehouse)
        var warehouseHistories = latestHistories
            .Where(h => IsWarehouseArea(h.Area?.Name))
            .ToList();

        long totalPartQuantity = warehouseHistories
            .Sum(h => (long)h.PartBatch.Quantity);

        // Total STK berdasarkan Area (menampilkan seluruh area yang terdaftar di database)
        var allAreas = await _dbContext.Areas.OrderBy(a => a.Id).ToListAsync();
        var totalStkCount = latestHistories.Count;

        var stkCountsByArea = latestHistories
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
                TotalQuantity = p.PartBatches.Sum(pb => pb.Quantity),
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
                TotalQuantity = p.PartBatches.Sum(pb => pb.Quantity),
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

        // Identifikasi Customer Keys & Supplier Keys
        var customerKeys = acceptancesInYear
            .Select(pa => pa.PartBatch?.Part?.Customer?.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .Take(5)
            .Cast<string>()
            .ToList();

        var supplierKeys = acceptancesInYear
            .Select(pa => pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .Take(5)
            .Cast<string>()
            .ToList();

        // Fallback keys jika database belum memiliki cukup data
        if (!customerKeys.Any())
        {
            var dbCustomers = await _dbContext.Customers.Take(5).Select(c => c.Name).ToListAsync();
            customerKeys = dbCustomers.Any() ? dbCustomers : new List<string> { "PT Shinsei Densi", "PT Toho Precision", "Customer A", "Customer B" };
        }

        if (!supplierKeys.Any())
        {
            var dbSuppliers = await _dbContext.Suppliers.Take(5).Select(s => s.Name).ToListAsync();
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

            var custValues = new Dictionary<string, int>();
            foreach (var key in customerKeys)
            {
                var sum = dayAcceptances
                    .Where(pa => (pa.PartBatch?.Part?.Customer?.Name ?? "") == key)
                    .Sum(pa => pa.PartBatch?.Quantity ?? 0);
                custValues[key] = sum;
            }

            var suppValues = new Dictionary<string, int>();
            foreach (var key in supplierKeys)
            {
                var sum = dayAcceptances
                    .Where(pa => (pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name ?? "") == key)
                    .Sum(pa => pa.PartBatch?.Quantity ?? 0);
                suppValues[key] = sum;
            }

            dailyByCustomer.Add(new TrendDataPointDto { Period = dayNames[i], Values = custValues });
            dailyBySupplier.Add(new TrendDataPointDto { Period = dayNames[i], Values = suppValues });
        }

        // 2. Mingguan (Minggu 1 - 4/5 di bulan berjalan)
        var currentMonth = today.Month;
        var startOfMonth = new DateTime(currentYear, currentMonth, 1);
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

            var custValues = new Dictionary<string, int>();
            foreach (var key in customerKeys)
            {
                var sum = weekAcceptances
                    .Where(pa => (pa.PartBatch?.Part?.Customer?.Name ?? "") == key)
                    .Sum(pa => pa.PartBatch?.Quantity ?? 0);
                custValues[key] = sum;
            }

            var suppValues = new Dictionary<string, int>();
            foreach (var key in supplierKeys)
            {
                var sum = weekAcceptances
                    .Where(pa => (pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name ?? "") == key)
                    .Sum(pa => pa.PartBatch?.Quantity ?? 0);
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

            var custValues = new Dictionary<string, int>();
            foreach (var key in customerKeys)
            {
                var sum = monthAcceptances
                    .Where(pa => (pa.PartBatch?.Part?.Customer?.Name ?? "") == key)
                    .Sum(pa => pa.PartBatch?.Quantity ?? 0);
                custValues[key] = sum;
            }

            var suppValues = new Dictionary<string, int>();
            foreach (var key in supplierKeys)
            {
                var sum = monthAcceptances
                    .Where(pa => (pa.PartBatch?.Supplier?.Name ?? pa.PartBatch?.Part?.Supplier?.Name ?? "") == key)
                    .Sum(pa => pa.PartBatch?.Quantity ?? 0);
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
