using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class PartBatchDto
{
    public int Id { get; set; }
    public string StkNumber { get; set; } = null!;
    public int Quantity { get; set; }
    public string Status { get; set; } = null!;
    public PartDto Part { get; set; } = null!;
    public MakerDto Maker { get; set; } = null!;
    public SupplierDto Supplier { get; set; } = null!;
    public DateTime? ExpiredDate { get; set; }
    public DateTime ReceivedDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PartBatchCreateDto
{
    public int PartId { get; set; }
    public string StkNumber { get; set; } = null!;
    public DateTime? ExpiredDate { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = null!;
    public DateTime ReceivedDate { get; set; }
}

public class PartBatchUpdateDto
{
    public int PartId { get; set; }
    public string StkNumber { get; set; } = null!;
    public DateTime? ExpiredDate { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = null!;
    public DateTime ReceivedDate { get; set; }
}

public class SelectedPartBatchDto
{
    public int Id { get; set; }
    public string ModelName { get; set; } = null!;
    public string PartCode { get; set; } = null!;
    public string PartName { get; set; } = null!;
    public string StkNumber { get; set; } = null!;
    public int Quantity { get; set; }
    public string Status { get; set; } = null!;
    public DateTime ReceivedDate { get; set; }
}
