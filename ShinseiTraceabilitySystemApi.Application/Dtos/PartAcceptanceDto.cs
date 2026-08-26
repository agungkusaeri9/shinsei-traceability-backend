namespace ShinseiTraceabilitySystemApi.Application.Dtos;
using System.ComponentModel.DataAnnotations;
using ShinseiTraceabilitySystemApi.Domain.Entites;

public class PartAcceptanceDto
{
    public int Id { get; set; }
    public string? StkNumber { get; set; }
    //public string? LotNumber { get; set; }
    public int? Qty { get; set; }
    public string? SupplierName { get; set; }
    public string? CustomerName { get; set; }
    public string? WorkerName { get; set; }
    public string? InventoryCode { get; set; }
    public string? PartNumber { get; set; }
    public string? PartName { get; set; }
    //public PartBatchDto PartBatch { get; set; } = null!;
    public DateTime ReceivedDate { get; set; }
    public DateTime? ExpiredDate { get; set; }
    //public UserDto Worker { get; set; } = null!;
    public int? AreaId { get; set; }  
    public string? AreaName { get; set; }
    public int? LocationId { get; set; }
    public string? LocationName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<PartHistoryDto>? Timelines { get; set; }
}

public class PartAcceptanceFullDto
{
    public int Id { get; set; }
   
    public PartBatchDto PartBatch { get; set; } = null!;
    public DateTime ReceivedDate { get; set; }
    public UserDto Worker { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PartAcceptanceCreateDto
{
    [Required]
    public string InventoryCode { get; set; } = string.Empty;


    //public string? LotNumber { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0.")]
    public int Quantity { get; set; }

    public int? SupplierId { get; set; }
    public int? CustomerId { get; set; }
    public int? AreaId { get; set; }

    [Required(ErrorMessage = "Location wajib dipilih.")]
    public int? LocationId { get; set; }

    public DateTime? ExpiredDate { get; set; }
}

public class PartAcceptanceUpdateDto
{
    [Required]
    public int? PartId { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0.")]
    public int Quantity { get; set; }

    [Required]
    public int? SupplierId { get; set; }

    [Required]
    public int? WorkerId { get; set; }

    public int? AreaId { get; set; }
    public int? LocationId { get; set; }

    public DateTime? ExpiredDate { get; set; }
}
