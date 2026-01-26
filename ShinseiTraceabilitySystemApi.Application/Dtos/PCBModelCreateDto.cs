using System.ComponentModel.DataAnnotations;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class PCBModelCreateDto
    {
        [Required]
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
    }
}