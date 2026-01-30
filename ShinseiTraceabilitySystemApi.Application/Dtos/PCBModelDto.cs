using System.ComponentModel.DataAnnotations;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class PCBModelDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PCBModelCreateDto
    {
        [Required]
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
    }

    public class PCBModelUpdateDto : PCBModelCreateDto
    {
    }
}
