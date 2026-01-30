using System.ComponentModel.DataAnnotations;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class OrderItemDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public PartBatchDto? PartBatch { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class OrderItemCreateDto
{
    [Required]
    public int PartBatchId { get; set; }

    // [Required]
    // [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0.")]
    // public int Quantity { get; set; }
}

public class OrderItemUpdateDto
{
    [Required]
    public int PartBatchId { get; set; }
}
