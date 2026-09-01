using System.ComponentModel.DataAnnotations;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class OrderItemDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public PartBatchDto? PartBatch { get; set; }
    public LineDto? Line { get; set; }
    public MachineDto? Machine { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class OrderItemCreateDto
{
    [Required]
    public int PartBatchId { get; set; }
    public int? LineId { get; set; }
    public int? MachineId { get; set; }
}

public class OrderItemUpdateDto
{
    [Required]
    public int PartBatchId { get; set; }
}
