namespace ShinseiTraceabilitySystemApi.Application.Dtos;
using System.ComponentModel.DataAnnotations;
using ShinseiTraceabilitySystemApi.Domain.Entites;

public class PartAcceptanceDto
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
    public string PartNumber { get; set; } = string.Empty;

    public string? LotNumber { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0.")]
    public int Quantity { get; set; }
    
    [Required]
    public int? MakerId { get; set; }

    [Required]
    public int? SupplierId { get; set; }

    //[Required]
    //public string STKNumber { get; set; } = null!;
    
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
    public int? MakerId { get; set; }

    [Required]
    public int? SupplierId { get; set; }

    [Required]
    public int? WorkerId { get; set; }
    
    public DateTime? ExpiredDate { get; set; }
}
