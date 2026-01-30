using System.ComponentModel.DataAnnotations;

namespace ShinseiTraceabilitySystemApi.Application.Dtos
{
    public class ModelPartDto
    {
        public int Id { get; set; }
        public int ModelId { get; set; }
        public string? ModelName { get; set; }
        public int PartId { get; set; }
        public string? PartName { get; set; }
        public string? PartCode { get; set; }
        public int Quantity { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class ModelPartCreateDto
    {
        [Required]
        public int ModelId { get; set; }

        [Required]
        public int PartId { get; set; }

        [Required]
        public int Quantity { get; set; }
    }

    public class ModelPartUpdateDto
    {
        [Required]
        public int ModelId { get; set; }

        [Required]
        public int PartId { get; set; }

        [Required]
        public int Quantity { get; set; }
    }
}
