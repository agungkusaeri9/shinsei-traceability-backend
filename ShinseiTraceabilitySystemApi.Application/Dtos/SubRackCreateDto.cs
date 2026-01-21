using System.ComponentModel.DataAnnotations;

namespace ShinseiTraceabilitySystemApi.Application.Dtos;

public class SubRackCreateDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Description { get; set; }

    [Required]
    public int RackId { get; set; }
}
