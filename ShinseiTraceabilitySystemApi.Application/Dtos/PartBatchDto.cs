using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class PartBatchDto
{
    public int Id { get; set; }
    public string StkNumber { get; set; } = null!;
    public string? LotNumber { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = null!;
    public bool MoistureProof { get; set; }
    public PartNewDto Part { get; set; } = null!;
    public MakerDto? Maker { get; set; }
    // public SupplierDto? Supplier { get; set; }
    public string? LatestHistory { get; set; }
    public string? LatestLocation { get; set; }
    public StockInLocationDto? StockInLocation { get; set; }
    public DateTime? ExpiredDate { get; set; }
    public DateTime ReceivedDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class StockInLocationDto
{
    public string? Rack { get; set; }
    public string? Shelf { get; set; }
    public string? Bin { get; set; }
    public string? Position { get; set; }
}

public class PartBatchCreateDto
{
    public int PartId { get; set; }
    public string StkNumber { get; set; } = null!;
    public DateTime? ExpiredDate { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = null!;
    public bool MoistureProof { get; set; } = false;
    public DateTime ReceivedDate { get; set; }
}

public class PartBatchUpdateDto
{
    public int PartId { get; set; }
    public string StkNumber { get; set; } = null!;
    public DateTime? ExpiredDate { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = null!;
    public bool MoistureProof { get; set; } = false;
    public DateTime ReceivedDate { get; set; }
}

public class SelectedPartBatchDto
{
    public int Id { get; set; }
    public string? ProductName { get; set; }
    public string PartCode { get; set; } = null!;
    public string PartName { get; set; } = null!;
    public string StkNumber { get; set; } = null!;
    public int Quantity { get; set; }
    public string Status { get; set; } = null!;
    public bool MoistureProof { get; set; }
    public DateTime ReceivedDate { get; set; }
}
