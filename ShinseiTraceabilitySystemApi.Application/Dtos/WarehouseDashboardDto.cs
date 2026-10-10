using System;
using System.Collections.Generic;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class WarehouseDashboardDto
{
    /// <summary>
    /// Total Part Acceptance dengan status Ready (Bulan Ini)
    /// </summary>
    public int TotalPartAcceptanceReady { get; set; }
    public long TotalPartAcceptanceReadyQuantity { get; set; }

    /// <summary>
    /// Total Part yang sudah di Stock In (Bulan Ini)
    /// </summary>
    public int TotalPartStockIn { get; set; }
    public long TotalPartStockInQuantity { get; set; }

    /// <summary>
    /// Total Transaksi Material Feeding (Bulan Ini)
    /// </summary>
    public int TotalMaterialFeeding { get; set; }

    /// <summary>
    /// Total Kuantitas Part Material Feeding (Bulan Ini)
    /// </summary>
    public long TotalMaterialFeedingQuantity { get; set; }

    /// <summary>
    /// Total unique part SKU yang berada di warehouse
    /// </summary>
    public int TotalPartsInWarehouse { get; set; }

    /// <summary>
    /// Total kuantitas fisik (pcs) seluruh part di warehouse
    /// </summary>
    public long TotalPartQuantity { get; set; }

    /// <summary>
    /// Total STK terdistribusi berdasarkan Area (Warehouse 1, Warehouse 2, SMT, Assembly, dsb)
    /// </summary>
    public List<AreaStkSummaryDto> StkByArea { get; set; } = new();

    /// <summary>
    /// Daftar part yang belum memiliki alokasi rak
    /// </summary>
    public List<PartWithoutRackDto> PartsWithoutRack { get; set; } = new();

    /// <summary>
    /// Log aktivitas Part Acceptance terbaru (STK Log)
    /// </summary>
    public List<RecentAcceptanceLogDto> RecentAcceptances { get; set; } = new();

    /// <summary>
    /// Trend penerimaan part inbound (group: Customer / Supplier, rentang: Harian, Mingguan, Bulanan pada tahun berjalan)
    /// </summary>
    public WarehouseTrendDto InboundTrend { get; set; } = new();
}

public class AreaStkSummaryDto
{
    public int AreaId { get; set; }
    public string AreaName { get; set; } = null!;
    public int StkCount { get; set; }
    public double Percentage { get; set; }
}

public class PartWithoutRackDto
{
    public int Id { get; set; }
    public string PartCode { get; set; } = null!;
    public string PartName { get; set; } = null!;
    public string? CustomerName { get; set; }
    public string? SupplierName { get; set; }
    public long TotalQuantity { get; set; }
    public int StkCount { get; set; }
    public string Status { get; set; } = "No Rack Assigned";
}

public class RecentAcceptanceLogDto
{
    public int Id { get; set; }
    public string StkNumber { get; set; } = null!;
    public string? SupplierName { get; set; }
    public string PartCode { get; set; } = null!;
    public string PartName { get; set; } = null!;
    public int Quantity { get; set; }
    public string? RackLocation { get; set; }
    public DateTime ReceivedDate { get; set; }
    public string Status { get; set; } = "Ready";
}

public class WarehouseTrendDto
{
    public List<string> CustomerKeys { get; set; } = new();
    public List<string> SupplierKeys { get; set; } = new();

    public List<TrendDataPointDto> DailyByCustomer { get; set; } = new();
    public List<TrendDataPointDto> WeeklyByCustomer { get; set; } = new();
    public List<TrendDataPointDto> MonthlyByCustomer { get; set; } = new();

    public List<TrendDataPointDto> DailyBySupplier { get; set; } = new();
    public List<TrendDataPointDto> WeeklyBySupplier { get; set; } = new();
    public List<TrendDataPointDto> MonthlyBySupplier { get; set; } = new();
}

public class TrendDataPointDto
{
    public string Period { get; set; } = null!;
    public Dictionary<string, long> Values { get; set; } = new();
}
